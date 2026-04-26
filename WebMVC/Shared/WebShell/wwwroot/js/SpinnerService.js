/* =========================================================
   SpinnerService.js
   Generic overlay + button spinners with async wrapping
   ========================================================= */

const SpinnerService = (() => {

    const SPINNER_ID = "cs-global-spinner";

    function ensureGlobalSpinner() {
        if (document.getElementById(SPINNER_ID)) return;

        const spinner = document.createElement("div");
        spinner.id = SPINNER_ID;
        spinner.className = "cs-spinner-overlay d-none";

        spinner.innerHTML = `
            <div class="cs-spinner-card" id="cs-spinner-card">
                <div class="cs-spinner-icon" id="cs-spinner-icon">
                    <div class="spinner-border text-primary"
                         role="status"
                         style="width: 3rem; height: 3rem;">
                    </div>
                </div>
                <div class="cs-spinner-text">
                    <span id="cs-spinner-message">Loading...</span>
                </div>
            </div>
        `;

        document.body.appendChild(spinner);
    }

    function showOverlay(targetSelector, message = "Loading...") {
        ensureGlobalSpinner();

        const target = document.querySelector(targetSelector);
        if (!target) return;

        if (!target.classList.contains("cs-overlay-host")) {
            target.classList.add("cs-overlay-host");
        }

        const spinner = document.getElementById(SPINNER_ID);

        // ✅ RESET STATE EVERY TIME
        resetSpinnerState(message);

        target.appendChild(spinner);
        spinner.classList.remove("d-none");
    }

    function hideOverlay() {
        const spinner = document.getElementById(SPINNER_ID);
        if (!spinner) return;

        spinner.classList.add("d-none");
    }

    /* ---------- Button Spinner ---------- */

    function showButtonSpinner(btn, text = "Saving...") {
        if (!btn) return;

        btn.dataset.originalHtml = btn.innerHTML;
        btn.disabled = true;

        btn.innerHTML = `
            <span class="spinner-border spinner-border-sm mr-1"
                  role="status"></span>
            ${text}
        `;
    }

    function hideButtonSpinner(btn) {
        if (!btn) return;

        btn.disabled = false;
        if (btn.dataset.originalHtml) {
            btn.innerHTML = btn.dataset.originalHtml;
        }
    }

    function showSuccess(message = "Done") {
        const icon = document.getElementById("cs-spinner-icon");
        const text = document.getElementById("cs-spinner-message");
        if (!icon || !text) return;

        icon.innerHTML = `
        <i class="fa-solid fa-circle-check text-success"
           style="font-size: 2.2rem;"></i>
    `;
        text.textContent = message;
    }

    function showError(message = "Something went wrong") {
        const icon = document.getElementById("cs-spinner-icon");
        const text = document.getElementById("cs-spinner-message");
        if (!icon || !text) return;

        icon.innerHTML = `
        <i class="fa-solid fa-circle-xmark text-danger"
           style="font-size: 2.2rem;"></i>
    `;
        text.textContent = message;
    }

    function resetSpinnerState(message = "Loading...") {
        const icon = document.getElementById("cs-spinner-icon");
        const text = document.getElementById("cs-spinner-message");

        if (!icon || !text) return;

        icon.innerHTML = `
        <div class="spinner-border text-primary"
             role="status"
             style="width: 3rem; height: 3rem;">
        </div>
    `;

        text.textContent = message;
    }

    /* ---------- Async Wrapper ---------- */

    async function withSpinner({
        container,
        message,
        button,
        buttonText,
        successMessage,
        errorMessage,
        autoHideDelay = 800,
        task
    }) {
        try {
            if (container) showOverlay(container, message);
            if (button) showButtonSpinner(button, buttonText);

            const result = await task();

            if (successMessage) {
                showSuccess(successMessage);
                await delay(autoHideDelay);
            }

            return result;
        }
        catch (err) {
            if (errorMessage) {
                showError(errorMessage);
                await delay(autoHideDelay);
            }
            throw err;
        }
        finally {
            if (container) hideOverlay();
            if (button) hideButtonSpinner(button);
        }
    }

    function delay(ms) {
        return new Promise(res => setTimeout(res, ms));
    }

    return {
        showOverlay,
        hideOverlay,
        showButtonSpinner,
        hideButtonSpinner,
        withSpinner,
        showSuccess,
        showError
    };
})();