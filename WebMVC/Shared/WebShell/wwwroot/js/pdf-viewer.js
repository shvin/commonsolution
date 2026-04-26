export class PdfViewer {
    constructor({ containerId, canvasId, pageNumId, pageCountId }) {
        this.container = document.getElementById(containerId);
        this.canvas = document.getElementById(canvasId);
        this.ctx = this.canvas.getContext("2d");
        this.pageNumEl = document.getElementById(pageNumId);
        this.pageCountEl = document.getElementById(pageCountId);

        this.pdfDoc = null;
        this.currentPage = 1;
        this.totalPages = 0;
        this.currentRenderTask = null;
    }

    /**
     * Load from a File or Blob
     */
    async load(fileOrBlob, startPage = 1) {
        const typedarray = await this._readFileAsArrayBuffer(fileOrBlob);
        await this._openDocument(typedarray, startPage);
    }

    /**
     * Load directly from a URL
     */
    async loadUrl(url, startPage = 1) {
        showLoading();
        const res = await fetch(url);
        if (!res.ok) throw new Error(`Failed to fetch PDF from ${url}`);
        const buffer = await res.arrayBuffer();
        await this._openDocument(new Uint8Array(buffer), startPage);
    }

    async _openDocument(typedarray, startPage) {
        try {
            this.pdfDoc = await window.pdfjsLib.getDocument(typedarray).promise;
            this.totalPages = this.pdfDoc.numPages;
            this.pageCountEl.textContent = this.totalPages;

            // 🔹 Update total pages in UI
            if (this.pageCountEl) {
                this.pageCountEl.textContent = this.totalPages;
            }

            // Start from requested page if valid
            this.currentPage = (startPage >= 1 && startPage <= this.totalPages)
                ? startPage
                : 1;

            await this.render(this.currentPage);
        } catch (err) {
            console.error("Error loading PDF:", err);
        }
    }

    async render(pageNum) {
        try {
            const page = await this.pdfDoc.getPage(pageNum);

            const pdfViewerBox = document.getElementById('pdfViewerBox');
            const pdfCanvas = document.getElementById('pdfCanvas');

            // Measure the actual container width (minus padding)
            const containerWidth = pdfViewerBox.clientWidth - 16;

            // Get unscaled page dimensions
            const unscaledViewport = page.getViewport({ scale: 1 });

            // Compute scale so PDF fits container width exactly
            const scale = containerWidth / unscaledViewport.width;

            const viewport = page.getViewport({ scale: scale });
            pdfCanvas.height = viewport.height;
            pdfCanvas.width = viewport.width;

            if (this.currentRenderTask) {
                this.currentRenderTask.cancel();
            }

            this.currentRenderTask = page.render({
                canvasContext: this.ctx,
                viewport: viewport
            });

            await this.currentRenderTask.promise;
            this.currentRenderTask = null;
            this.pageNumEl.textContent = pageNum;
            hideLoading();
        } catch (err) {
            if (err?.name === "RenderingCancelledException") {
                console.debug("Rendering cancelled for page", pageNum);
            } else {
                console.error("Render error:", err);
            }
            hideLoading();
            this.currentRenderTask = null;
        }
    }

    nextPage() {
        if (this.currentPage < this.totalPages) {
            this.currentPage++;
            this.render(this.currentPage);
        }
    }

    prevPage() {
        if (this.currentPage > 1) {
            this.currentPage--;
            this.render(this.currentPage);
        }
    }

    _readFileAsArrayBuffer(fileOrBlob) {
        return new Promise((resolve, reject) => {
            const reader = new FileReader();
            reader.onload = e => resolve(new Uint8Array(e.target.result));
            reader.onerror = reject;
            reader.readAsArrayBuffer(fileOrBlob);
        });
    }
}