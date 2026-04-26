var aiChat = (function () {
    var connection = null;
    var aiResponseBuffer = "";
    var currentAiMessage = null;

    function init() {
        // Setup SignalR
        connection = new signalR.HubConnectionBuilder()
            .withUrl("/chathub")
            .build();

        connection.start()
            .then(() => {
                console.log("✅ Connected to SignalR hub");

                const chatId = getAttr("data-chatid");
                const pageContext = getAttr("data-pagecontext");
                const caseId = getAttr("data-caseid");

                if (connection.state === signalR.HubConnectionState.Connected) {
                    return connection.invoke("JoinChat", chatId, pageContext, caseId);
                } else {
                    console.warn("Connection not in Connected state after start():", connection.state);
                    // optionally try to start again
                    return connection.start().then(() =>
                        connection.invoke("JoinChat", chatId, pageContext, caseId)
                    );
                }
            })
            .catch(err => console.error("SignalR error:", err.toString()));

        // Receive streaming updates
        connection.on("ReceiveAIResponse", onReceiveChunk);
        connection.on("ReceiveAIResponseFinal", onReceiveFinal);

        // Wire events
        $("#sendButton").on("click", sendMessage);
        $("#userQuestion").on("keypress", function (e) {
            if (e.which === 13 && !$("#sendButton").prop("disabled")) {
                sendMessage();
                return false;
            }
        });
    }

    let startingPromise = null;

    async function ensureConnected() {
        if (connection.state === signalR.HubConnectionState.Connected) return;
        if (connection.state === signalR.HubConnectionState.Connecting && startingPromise) {
            await startingPromise;
            return;
        }
        // if disconnected, try to start (simple single attempt)
        startingPromise = connection.start();
        try {
            await startingPromise;
        } finally {
            startingPromise = null;
        }
    }

    async function sendMessage() {
        const question = $("#userQuestion").val().trim();
        if (question === "") return;

        const chatBox = $("#chatMessages");
        const timestamp = getFormattedTimestamp();
        const uid = `id${Date.now()}`;

        // user bubble
        chatBox.append(`
            <div class="question-box text-right">
                <div>${escapeHtml(question)}</div>
                <div class="meta">${timestamp}</div>
            </div>
        `);

        // assistant placeholder
        chatBox.append(`
            <div class="chat-block">
                <div id="${uid}-answer" class="chat-message assistant">
                    <div class="message-content">
                        <span class="spinner-border spinner-border-sm text-secondary" role="status"></span>
                        <span class="streaming-text">
                            <i class="fas fa-robot"></i> Thinking...
                        </span>
                    </div>
                </div>
            </div>
        `);

        currentAiMessage = $(".chat-message.assistant").last().find(".streaming-text");
        aiResponseBuffer = "";

        $("#userQuestion").val("");
        $("#sendButton").prop("disabled", true);

        const chatId = getAttr("data-chatid");
        const pageContext = getAttr("data-pagecontext");
        const caseId = getAttr("data-caseid");

        try {
            await ensureConnected();
        } catch (err) {
            console.error("Reconnect/start failed — not sending:", err.toString());
            $("#sendButton").prop("disabled", false);
            return;
        }

        connection.invoke("StreamAIResponse", chatId, question, uid)
            .catch(err => {
                console.error("❌", err.toString());
                $("#sendButton").prop("disabled", false);
            });

        chatBox.scrollTop(chatBox[0].scrollHeight);
    }

    function onReceiveChunk(responseId, token) {
        if (token === "[DONE]") {
            $("#sendButton").prop("disabled", false);
        } else {
            var spinner = currentAiMessage.siblings(".spinner-border");
            if (spinner.length) spinner.remove();

            aiResponseBuffer += token;
            currentAiMessage.html(formatText(aiResponseBuffer));

            $("#chatMessages").scrollTop($("#chatMessages")[0].scrollHeight);
        }
    }

    function onReceiveFinal(responseId, finalHtml) {
        $("#sendButton").prop("disabled", false);
        $("#chatMessages").scrollTop($("#chatMessages")[0].scrollHeight);
    }

    // Helpers
    function getAttr(attr) {
        return document.body.getAttribute(attr);
    }

    function getFormattedTimestamp() {
        const now = new Date();
        return now.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
    }

    function formatText(text) {
        text = escapeHtml(text);
        text = text.replace(/\*\*(.*?)\*\*/g, "<strong>$1</strong>");
        text = text.replace(/\n/g, "<br>");
        return text;
    }

    function escapeHtml(unsafe) {
        return unsafe
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }

    return {
        init: init
    };
})();