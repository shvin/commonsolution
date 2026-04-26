(function () {

    // Prevent double initialization (SPA / partial reload safety)
    if (window.__signalrStarted) return;
    window.__signalrStarted = true;

    console.log("🚀 SignalR init at", performance.now());

    // Global state (explicit and intentional)
    window.connection = null;
    window.connectionReadyResolved = false;
    window.pendingChatMessages = [];

    // Public promise: pages wait on THIS, nothing else
    window.connectionReady = new Promise((resolve, reject) => {

        const body = document.body;
        const chatId = body?.dataset.chatid;
        const pageContext = body?.dataset.pagecontext;
        const chatEntityId = body?.dataset.chatentityid;

        const chatEnabled = body?.dataset.chatEnabled === "true";

        if (!chatEnabled) {
            console.log("ℹ️ Chat disabled on this page");
            resolve(null);
            return;
        }

        console.log(`Joining chat ${chatId} | Page=${pageContext} | Case=${chatEntityId ?? "ALL"}`);

        // Page does not support chat
        if (!chatId || chatId.trim() === "") {
            console.log("ℹ️ No chat on this page");
            resolve(null);
            return;
        }

        // Build connection (NO side effects yet)
        const conn = new signalR.HubConnectionBuilder()
            .withUrl("/chathub", {
                transport: signalR.HttpTransportType.WebSockets,
                skipNegotiation: true
            })
            .withAutomaticReconnect()
            .build();

        // Expose connection ONCE
        window.connection = conn;

        // Start SignalR
        conn.start()
            .then(() => conn.invoke("JoinChat", chatId, pageContext, chatEntityId))
            .then(() => {
                console.log("✅ SignalR connected");
                window.connectionReadyResolved = true;
                resolve(conn);

                // 🔥 Flush any queued messages
                flushPendingMessages();
            })
            .catch(err => {
                console.error("❌ SignalR failed", err);
                reject(err);
            });
    });

    // -------- Helpers (layout-owned) --------

    async function flushPendingMessages() {
        if (!window.connectionReadyResolved) return;
        if (!window.pendingChatMessages.length) return;

        const conn = await window.connectionReady;
        if (!conn) return;

        while (window.pendingChatMessages.length > 0) {
            const payload = window.pendingChatMessages.shift();
            sendPayloadInternal(conn, payload);
        }
    }

    async function sendPayloadInternal(conn, payload) {
        const body = document.body;

        try {
            await conn.invoke(
                "StreamAIResponse",
                body.dataset.chatid,
                payload.question,
                payload.uid
            );
        } catch (err) {
            console.error("❌ Failed to send queued message", err);
        }
    }

    // Expose ONE safe send function for pages
    window.sendChatPayload = function (payload) {
        if (!window.connectionReadyResolved) {
            window.pendingChatMessages.push(payload);
            console.log("⏳ Message queued (SignalR not ready)");
            return;
        }

        window.connectionReady.then(conn => {
            if (!conn) return;
            sendPayloadInternal(conn, payload);
        });
    };

})();