/*
 * AI Chat Engine
 * Version: 2.0.0
 * Compatibility: ChatHub v1
 * Created: 2026-Feb-22
 * Ref: https://chatgpt.com/c/699a637d-556c-8320-bfa4-47e9eb0411c6
 */
var aiChat = (function () {

    // ===============================
    // Internal state
    // ===============================
    var connection = null;

    //var aiResponseBuffer = "";
    var markdownBuffer = "";
    var ndjsonBuffer = "";

    var currentAiMessage = null;
    var currentTimestampId = null;
    var statusMap = {};
    var startingPromise = null;
    var config = {};sGenerationActive = false;
    var currentUid = null;        

    // ===============================
    // Default configuration
    // ===============================
    const defaultConfig = {
        showStatusBar: true,
        placeholderText: "Processing request…",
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
                const chatEntityId = getAttr("data-chatentityid");

                return connection.invoke("JoinChat", chatId, pageContext, chatEntityId || null);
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

        $("#stopButton").on("click", stopGeneration);

        $("#userQuestion").on("keypress", function (e) {
            if (e.which === 13 && !$("#sendButton").prop("disabled")) {
                sendMessage();
                return false;
            }
        });
    }

    // ===============================
    // Toggle UI Helper
    // ===============================
    function toggleInputState(isStreaming) {
        if (isStreaming) {
            $("#sendButton").hide();
            $("#stopButton").css("display", "flex"); // Show flex to center items
            $("#userQuestion").prop("disabled", true);
        } else {
            $("#sendButton").show();
            $("#stopButton").hide();
            $("#userQuestion").prop("disabled", false).focus();
            $("#sendButton").prop("disabled", false);
        }
    }

    // ===============================
    // STOP Generation Logic
    // ===============================
    function stopGeneration() {
        // 1. Check if we have an ID to stop
        if (!isGenerationActive || !currentUid) return;

        console.log("🛑 User stopped generation for:", currentUid);

        // 2. Capture the ID locally before we clear it
        const idToStop = currentUid;

        // 3. Clear buffer immediately
        aiResponseBuffer = ""; 

        // 4. Force Visual Status Update (Use local variable 'idToStop')
        // We simulate a status update because the server might not send one if it's already done.
        onReceiveStatus({
            responseId: idToStop,
            stage: "stopped",
            message: "Stopped by user",
            level: "warning"
        });

        // 5. Update Chat Bubble
        if (currentAiMessage) {
            currentAiMessage.append("<br><em>(Stopped by user)</em>");
        }

        // 6. Call Server (Fire and forget)
        connection.invoke("StopGeneration", idToStop)
            .catch(err => console.error("Server stop ignored:", err));

        // 7. FINALLY, clear the state
        finishGeneration();

        // 1. Force update timestamp if it's currently blank
        // (This happens if user stops before the first chunk arrived)
        if (currentTimestampId) {
            const $timeEl = $("#" + currentTimestampId);
            if ($timeEl.length && $timeEl.text().trim() === "") {
                $timeEl.text(getTimestamp());
            }
        }

        // 1. Visually reset UI
        toggleInputState(false);
    }

    // ===============================
    // Send message
    // ===============================
    async function sendMessage() {

        const question = $("#userQuestion").val().trim();
        if (!question) return;

        const timestamp = getTimestamp(); // Get the current time

        // --- Hide Welcome/Suggestions when chat starts ---
        $("#chatWelcomeContainer").remove();

        const chatBox = $("#chatMessages");
        const uid = `id${Date.now()}`;

        // 3. FIX: Store the UID so stopGeneration can use it
        currentUid = uid;

        // Create a specific ID for the timestamp span
        const timeId = `time-${uid}`;
        const statusId = `status-${uid}`;    // ID for the status line

        // Store this timeId in the module state so onReceiveChunk can find it later
        currentTimestampId = timeId;

        // User bubble
        chatBox.append(`
            <div class="msg-row msg-user">
                <span class="msg-label">User <span class="msg-time">${timestamp}</span></span>
                <div class="msg-content">${escapeHtml(question)}</div>
            </div>
        `);

        // 2. Assistant Message (String Method)
        const assistantHtml = `
            <div class="msg-row msg-ai chat-message assistant">
                <span class="msg-label">Assistant <span id="${timeId}" class="msg-time"></span><span id="${statusId}" class="ai-status-indicator"></span>
                </span><div class="msg-content"><span class="streaming-text"></span>
                </div>
            </div>
        `;

        // Append to DOM
        chatBox.append(assistantHtml);

        // 3. Map the Status Element (Using jQuery ID Selector)
        // We grab [0] to get the underlying DOM element needed for innerHTML updates later
        const $statusEl = $("#" + statusId);

        if ($statusEl.length > 0) {
            statusMap[uid] = $statusEl[0];
        } else {
            console.error("❌ Could not find status element:", statusId);
        }

        // hook streaming target
        currentAiMessage = $(".chat-message.assistant").last().find(".streaming-text");

        //aiResponseBuffer = "";
        markdownBuffer = "";
        ndjsonBuffer = "";

        $("#userQuestion").val("");
        $("#sendButton").prop("disabled", true);

        // 1. SET STATE TO ACTIVE
        isGenerationActive = true;
        toggleInputState(true); // Switch buttons

        await ensureConnected();

        // get context identifiers
        const chatId = getAttr("data-chatid");
        const pageContext = getAttr("data-pagecontext");
        const chatEntityId = getAttr("data-chatentityid") || null;

        connection.invoke("StreamAIResponse", chatId, question, uid)
            .then(() => {
                // ✅ FIX: This runs when the server function finishes, 
                // regardless of whether "[DONE]" was sent or not.

                // Only run this if the button is still disabled (meaning [DONE] wasn't caught)
                if ($("#sendButton").prop("disabled")) {
                    $("#sendButton").prop("disabled", false);
                }
                // If the promise finishes normally, reset UI
                // But only if user didn't already click stop
                // If 'currentUid' has changed, it means the user started a NEW chat,
                // so this old request should NOT mess with the buttons.
                if (isGenerationActive && currentUid === uid) {
                    toggleInputState(false);
                    isGenerationActive = false;
                    highlightCode();
                }
            })
            .catch(err => {
                if (currentUid === uid) {
                    console.error("Send failed:", err);
                    $("#sendButton").prop("disabled", false);
                    toggleInputState(false);
                    isGenerationActive = false;
                    finishGeneration();
                }
            });

        chatBox.scrollTop(chatBox[0].scrollHeight);

        const textarea = document.getElementById("userQuestion");
        textarea.value = "";
        textarea.style.height = "38px"; // match button height
        textarea.style.overflowY = "hidden";
    }

    function finishGeneration() {
        isGenerationActive = false;
        toggleInputState(false); // Switch buttons back
        currentUid = null;
        highlightCode();
    }

    // ===============================
    // Status Handling (INLINE)
    // ===============================
    function onReceiveStatus(status) {

        console.log(status.stage);

        // Optional: Ignore status updates from previous IDs
        if (status.responseId !== currentUid && status.stage !== 'stopped') return;

        // 1. Find the element using the map
        const el = statusMap[status.responseId];
        if (!el) return;
        
        // 2. Determine Icon based on stage
        let icon = "✨"; // Default: Thinking
        if (status.stage === "searching") icon = "⏳";
        if (status.stage === "received") icon = "⏳";
        if (status.stage === "thinking") icon = "🧠";
        if (status.stage === "context-ready") icon = "✓";
        if (status.stage === "answering") icon = "✍️";
        if (status.stage === "completed") icon = "✓";
        if (status.stage === "stopped") icon = "🛑"; 
        if (status.level === "warning") icon = "⚠️";
        if (status.level === "error") icon = "❌";
        if (status.level === "failed") icon = "❌";

        // 3. Update the text
        // We use a small fade animation via CSS when text changes
        el.innerHTML = `<span>${icon} ${status.message}</span>`;
        
        // 4. Handle "Answering" Transition
        // When actual answering starts, we fade out this status bar 
        // so focus shifts to the text streaming below.
        if (status.stage === "answering") {
            setTimeout(() => {
                el.classList.add("fade-out");
            }, 1000);
        }

        // 5. Cleanup on Complete
        if (status.stage === "completed" || status.stage === "stopped") {
            // Remove from DOM after a second
            setTimeout(() => {
                if (el) {
                    el.remove();
                    delete statusMap[status.responseId]; // Clear memory
                }
            }, 1200);
        }
    }

    // ===============================
    // Streaming handlers
    // ===============================
    function onReceiveChunk_OLD(responseId, token) {        

        // 🛑 Strict ID Check
        // Even if generation is "active", we must ensure this packet 
        // belongs to the CURRENT request, not the old one we just tried to stop.
        if (responseId !== currentUid) return;

        // 1. CHECK FLAG: If user stopped it, ignore incoming data
        //if (!isGenerationActive) return; REQUIRED??

        if (token === "[DONE]") {
            console.log("✅ AI streaming complete");
            $("#sendButton").prop("disabled", false);

            // Success State
            toggleInputState(false);
            isGenerationActive = false;
            highlightCode();

            finishGeneration();

            // OPTIONAL: Re-run highlight.js on all code blocks to ensure styling sticks
            document.querySelectorAll('pre code').forEach((block) => {
                highlight.highlightElement(block);
            });
        }
        else {

            // --- NEW LOGIC START ---
            // If buffer is empty, this is the first token. Update time using ID.
            if (aiResponseBuffer === "") {
                setTimeout(() => {
                    $("#" + currentTimestampId).text(getTimestamp());
                }, 1000);
            }
            // --- NEW LOGIC END ---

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
            currentAiMessage.html(htmlOutput.trim());

            // scroll as chunks arrive
            $("#chatMessages").scrollTop($("#chatMessages")[0].scrollHeight);
        }
    }
    function onReceiveChunk(responseId, token) {

        if (responseId !== currentUid) return;

        if (token === "[DONE]") {
            finalizeStreaming();
            return;
        }

        // First token timestamp
        if (markdownBuffer === "" && ndjsonBuffer === "") {
            setTimeout(() => {
                $("#" + currentTimestampId).text(getTimestamp());
            }, 500);
        }

        var spinner = currentAiMessage.siblings(".spinner-border");
        if (spinner.length) spinner.remove();

        // ===============================
        // HYBRID STREAMING LOGIC
        // ===============================

        ndjsonBuffer += token;

        let lines = ndjsonBuffer.split("\n");
        ndjsonBuffer = lines.pop(); // keep incomplete line

        lines.forEach(line => {
            if (!line.trim()) return;

            // Attempt JSON parse
            try {
                const obj = JSON.parse(line);

                if (obj.event) {
                    handleStructuredEvent(obj);
                    return;
                }

            } catch (e) {
                // Not JSON → treat as markdown
            }

            markdownBuffer += line + "\n";
        });

        renderMarkdown();

        $("#chatMessages").scrollTop($("#chatMessages")[0].scrollHeight);
    }

    function renderMarkdown() {

        if (!markdownBuffer.trim()) return;

        let htmlOutput = marked.parse(markdownBuffer);

        htmlOutput = htmlOutput.replace(/\[(\d+)\]/g, (_, index) =>
            `<a href="#page-marker-${index}" class="context-link">[${index}]</a>`
        );

        currentAiMessage.html(htmlOutput.trim());

        highlightCode();
    }

    function handleStructuredEvent(obj) {

        switch (obj.event) {

            case "meta":
                renderMeta(obj);
                break;

            case "section":
                renderSection(obj);
                break;

            case "append":
                renderAppend(obj);
                break;

            case "replace":
                renderReplace(obj);
                break;

            case "complete":
                finalizeStreaming();
                break;

            default:
                console.warn("Unknown structured event:", obj);
        }
    }

    function renderMeta(obj) {

        const label = escapeHtml(obj.label || obj.value || "");
        const type = escapeHtml(obj.type || "info");

        currentAiMessage.prepend(`
        <div class="ai-meta-badge ai-meta-${type}">
            ${label}
        </div>
    `);
    }

    function renderSection(obj) {

        const title = obj.title
            ? `<div class="ai-section-title">${escapeHtml(obj.title)}</div>`
            : "";

        const body = obj.markdown
            ? marked.parse(obj.markdown)
            : `<div>${escapeHtml(obj.content || "")}</div>`;

        currentAiMessage.append(`
        <div class="ai-section ai-section-${escapeHtml(obj.type || "default")}">
            ${title}
            <div class="ai-section-body">
                ${body}
            </div>
        </div>
    `);

        highlightCode();
    }

    function renderAppend(obj) {

        if (!obj.markdown) return;

        markdownBuffer += obj.markdown;
        renderMarkdown();
    }

    function renderReplace(obj) {

        if (!obj.markdown) return;

        let htmlOutput = marked.parse(obj.markdown);
        currentAiMessage.html(htmlOutput);

        highlightCode();
    }

    function finalizeStreaming() {

        console.log("✅ Streaming complete");

        $("#sendButton").prop("disabled", false);

        finishGeneration();

        document.querySelectorAll('pre code').forEach((block) => {
            highlight.highlightElement(block);
        });
    }

    // Helper for highlighting (to avoid repetition)
    function highlightCode() {
        document.querySelectorAll('pre code').forEach((block) => {
            highlight.highlightElement(block);
        });
    }
    function onReceiveFinal(responseId, finalRawMarkdown) {

        // 🛑 Strict ID Check
        if (responseId !== currentUid) return;

        // Treat the final input as Markdown, not just plain text
        let formattedHtml = marked.parse(finalRawMarkdown);

        // Apply custom citations again
        formattedHtml = formattedHtml.replace(/\[(\d+)\]/g, (_, index) =>
            `<a href="#page-marker-${index}" class="context-link">[${index}]</a>`
        );

        currentAiMessage.html(formattedHtml);

        // 6. FIX: Ensure we finish generation here too (in case [DONE] was missed)
        finishGeneration();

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
    function getTimestamp() {
        const now = new Date();
        // Use 'en-IN' if you want to force India format, or [] for browser default
        return now.toLocaleString([], {
            month: 'short',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    }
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