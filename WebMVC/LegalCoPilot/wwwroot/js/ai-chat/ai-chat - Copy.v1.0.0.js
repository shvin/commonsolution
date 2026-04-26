/*!
 * LegalGENIE AI Chat Engine
 * Version: 1.0.0
 * Compatibility: ChatHub v1
 * Last Updated: 2025-12-13
 */


var aiChat = (function () {

    // ===============================
    // Internal state
    // ===============================
    var connection = null;
    var aiResponseBuffer = "";
    var currentAiMessage = null;
    var startingPromise = null;
    var config = {};

    // ===============================
    // Default configuration
    // ===============================
    const defaultConfig = {
        showStatusBar: true,
        placeholderText: "Analyzing documents…",
        allowGeneralAnswer: true
    };

    // ===============================
    // Init (called from page)
    // ===============================
    function init(options = {}) {
        config = { ...defaultConfig, ...options };

        setupSignalR();
        wireUIEvents();
    }

    // ===============================
    // SignalR setup
    // ===============================
    function setupSignalR() {
        connection = new signalR.HubConnectionBuilder()
            .withUrl("/chathub")
            .build();

        startingPromise = connection.start()
            .then(() => {
                const chatId = getAttr("data-chatid");
                const pageContext = getAttr("data-pagecontext");
                const caseId = getAttr("data-caseid");

                return connection.invoke("JoinChat", chatId, pageContext, caseId || null);
            })
            .catch(err => console.error("SignalR error:", err));

        connection.on("ReceiveAIResponse", onReceiveChunk);
        connection.on("ReceiveAIResponseFinal", onReceiveFinal);
        connection.on("ReceiveChatStatus", onReceiveStatus);
    }

    async function ensureConnected() {
        if (connection.state === signalR.HubConnectionState.Connected) return;
        if (startingPromise) await startingPromise;
    }

    // ===============================
    // Status handling (CORE UX)
    // ===============================
    function onReceiveStatus(status) {
        if (!config.showStatusBar) return;

        showStatus(status.message, status.level);

        if (status.stage === "completed") {
            hideStatus();
        }
    }

    function showStatus(message, level = "info") {
        const bar = document.getElementById("chatStatusBar");
        const text = document.getElementById("chatStatusText");
        if (!bar || !text) return;

        bar.style.display = "block";
        text.textContent = message;

        bar.classList.remove("text-warning", "text-danger");
        if (level === "warning") bar.classList.add("text-warning");
        if (level === "error") bar.classList.add("text-danger");
    }

    function hideStatus(delay = 800) {
        const bar = document.getElementById("chatStatusBar");
        if (!bar) return;
        setTimeout(() => bar.style.display = "none", delay);
    }

    // ===============================
    // UI events
    // ===============================
    function wireUIEvents() {
        $("#sendButton").on("click", sendMessage);
        $("#userQuestion").on("keypress", function (e) {
            if (e.which === 13 && !$("#sendButton").prop("disabled")) {
                sendMessage();
                return false;
            }
        });
    }

    // ===============================
    // Send message
    // ===============================
    async function sendMessage() {

        const question = $("#userQuestion").val().trim();
        if (!question) return;

        // --- Hide Welcome/Suggestions when chat starts ---
        $("#chatWelcomeContainer").remove();

        const chatBox = $("#chatMessages");
        const uid = `id${Date.now()}`;

        // User bubble
        chatBox.append(`
            <div class="msg-row msg-user">
                <div class="msg-avatar">U</div>
                <div class="msg-content">${escapeHtml(question)}</div>
            </div>
        `);

        // Assistant placeholder
        chatBox.append(`
            <div class="msg-row msg-ai chat-message assistant">
                <div class="msg-avatar">AI</div>
                <div class="msg-content">
                    <span class="spinner-border spinner-border-sm text-secondary"></span>
                    <span class="streaming-text">
                        <i class="fas fa-search mr-1"></i>
                        ${config.placeholderText}
                    </span>
                </div>
            </div>
        `);

        // hook streaming target
        currentAiMessage = $(".chat-message.assistant").last().find(".streaming-text");
        aiResponseBuffer = "";

        $("#userQuestion").val("");
        $("#sendButton").prop("disabled", true);

        await ensureConnected();

        // get context identifiers
        const chatId = getAttr("data-chatid");
        const pageContext = getAttr("data-pagecontext");
        const caseId = getAttr("data-caseid") || null;

        connection.invoke("StreamAIResponse", chatId, question, uid)
            .catch(err => {
                console.error("Send failed:", err);
                $("#sendButton").prop("disabled", false);
            });

        chatBox.scrollTop(chatBox[0].scrollHeight);
    }

    // ===============================
    // Streaming handlers
    // ===============================
    function onReceiveChunk(responseId, token) {
        console.log(token);
        if (token === "[DONE]")
        {
            console.log("✅ AI streaming complete");
            $("#sendButton").prop("disabled", false);

            // OPTIONAL: Re-run highlight.js on all code blocks to ensure styling sticks
            document.querySelectorAll('pre code').forEach((block) => {
                highlight.highlightElement(block);
            });
        }
        else
        {
            // remove spinner if present
            var spinner = currentAiMessage.siblings(".spinner-border");
            if (spinner.length) spinner.remove();

            // 1. Accumulate the raw markdown text
            aiResponseBuffer += token;

            // 2. Convert to HTML using the Library (Handles Tables, Bold, Code, Headers)
            let htmlOutput = marked.parse(aiResponseBuffer);

            // 3. Apply your custom "Page Marker" links [1] -> <a href...>
            // We do this AFTER markdown parsing so it doesn't break syntax
            htmlOutput = htmlOutput.replace(/\[(\d+)\]/g, (_, index) =>
                `<a href="#page-marker-${index}" class="context-link">[${index}]</a>`
            );

            // 4. Update UI
            currentAiMessage.html(htmlOutput);

            // scroll as chunks arrive
            $("#chatMessages").scrollTop($("#chatMessages")[0].scrollHeight);
        }
    }

    function onReceiveFinal() {
        // Treat the final input as Markdown, not just plain text
        let formattedHtml = marked.parse(finalRawMarkdown);

        // Apply custom citations again
        formattedHtml = formattedHtml.replace(/\[(\d+)\]/g, (_, index) =>
            `<a href="#page-marker-${index}" class="context-link">[${index}]</a>`
        );

        currentAiMessage.html(formattedHtml);

        // 1) Extract the References block logic...
        // (Your existing logic for references and buttons remains exactly the same here)
        const refMatch = formattedHtml.match(/<div class="references[\s\S]*$/i);
        // ... rest of your code ...

        // Ensure code blocks are highlighted
        document.querySelectorAll('pre code').forEach((block) => {
            highlight.highlightElement(block);
        });
    }

    // ===============================
    // Helpers
    // ===============================
    function getAttr(attr) {
        return document.body.getAttribute(attr);
    }

    function formatText(text) {
        return escapeHtml(text)
            .replace(/\*\*(.*?)\*\*/g, "<strong>$1</strong>")
            .replace(/\n/g, "<br>");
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
        init
    };
})();