/* =========================================================
   DialogService.js (Bootstrap 4 Compatible)
   Generic wrapper for Confirmations and Alerts
   ========================================================= */

const DialogService = (() => {
    const MODAL_ID = "cs-global-confirmation-modal";
    let resolvePromise = null;

    function ensureModalExists() {
        if (document.getElementById(MODAL_ID)) return;

        const modalHtml = `
            <div class="modal fade" id="${MODAL_ID}" tabindex="-1" role="dialog" aria-hidden="true" data-backdrop="static">
                <div class="modal-dialog modal-dialog-centered" role="document">
                    <div class="modal-content shadow-lg border-0">
                        <div class="modal-header border-0 pb-0">
                            <h5 class="modal-title font-weight-bold" id="cs-dialog-title">Notice</h5>
                            <button type="button" class="close" data-dismiss="modal" aria-label="Close">
                                <span aria-hidden="true">&times;</span>
                            </button>
                        </div>
                        <div class="modal-body py-4">
                            <div class="d-flex align-items-start">
                                <div id="cs-dialog-icon" class="mr-3 mt-1"></div>
                                <div>
                                    <p id="cs-dialog-message" class="mb-0 text-secondary" style="font-size: 1.05rem;"></p>
                                </div>
                            </div>
                        </div>
                        <div class="modal-footer border-0 pt-0 bg-light rounded-bottom">
                            <!-- Cancel Button (Hidden in Alert mode) -->
                            <button type="button" class="btn btn-outline-secondary px-4" data-dismiss="modal" id="cs-dialog-cancel">Cancel</button>
                            <!-- Confirm/OK Button -->
                            <button type="button" class="btn btn-primary px-4" id="cs-dialog-confirm">OK</button>
                        </div>
                    </div>
                </div>
            </div>
        `;

        $('body').append(modalHtml);

        // Handle Confirm/OK Click
        $("#cs-dialog-confirm").on("click", function () {
            if (resolvePromise) resolvePromise(true);
            $('#' + MODAL_ID).modal('hide');
        });

        // Handle Modal Hidden (Cleanup)
        $('#' + MODAL_ID).on('hidden.bs.modal', function () {
            if (resolvePromise) {
                resolvePromise(false);
                resolvePromise = null;
            }
        });
    }

    function setContent(title, message, btnText, variant, iconHtml) {
        $("#cs-dialog-title").text(title);
        $("#cs-dialog-message").html(message);
        $("#cs-dialog-confirm").text(btnText);

        // Reset classes
        const btn = $("#cs-dialog-confirm");
        btn.removeClass("btn-danger btn-primary btn-success btn-warning btn-info").addClass(`btn-${variant}`);

        // Set Icon
        const iconContainer = $("#cs-dialog-icon");
        iconContainer.html(iconHtml);
    }

    /**
     * Shows a Yes/No confirmation dialog.
     */
    function confirm({
        title = "Are you sure?",
        message = "This action cannot be undone.",
        confirmText = "Confirm",
        cancelText = "Cancel",
        variant = "danger"
    } = {}) {
        ensureModalExists();

        // 1. Ensure Cancel button is VISIBLE
        $("#cs-dialog-cancel").show().text(cancelText);

        // 2. Determine Icon
        let icon = "";
        if (variant === 'danger') icon = `<i class="fas fa-exclamation-triangle text-danger fa-2x"></i>`;
        else if (variant === 'primary') icon = `<i class="fas fa-question-circle text-primary fa-2x"></i>`;

        setContent(title, message, confirmText, variant, icon);

        return new Promise((resolve) => {
            resolvePromise = resolve;
            $('#' + MODAL_ID).modal('show');
        });
    }

    /**
     * Shows a generic OK info/success dialog.
     */
    function alert({
        title = "Notice",
        message = "Operation completed successfully.",
        okText = "OK",
        variant = "success"
    } = {}) {
        ensureModalExists();

        // 1. HIDE Cancel button (The key difference)
        $("#cs-dialog-cancel").hide();

        // 2. Determine Icon
        let icon = "";
        if (variant === 'success') icon = `<i class="fas fa-check-circle text-success fa-2x"></i>`;
        else if (variant === 'info') icon = `<i class="fas fa-info-circle text-info fa-2x"></i>`;
        else if (variant === 'danger') icon = `<i class="fas fa-times-circle text-danger fa-2x"></i>`;

        setContent(title, message, okText, variant, icon);

        return new Promise((resolve) => {
            resolvePromise = resolve;
            $('#' + MODAL_ID).modal('show');
        });
    }

    return {
        confirm,
        alert
    };
})();