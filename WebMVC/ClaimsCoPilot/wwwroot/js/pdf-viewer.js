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

        this.zoomFactor = 1.0; // 100% by default
        this.defaultZoomFactor = 1.0;  // track initial state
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

            if (this.pageCountEl) {
                this.pageCountEl.textContent = this.totalPages;
            }

            // Reset zoom state on new doc load
            this.defaultZoomFactor = 1.0;
            this.zoomFactor = this.defaultZoomFactor;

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
            const ctx = pdfCanvas.getContext("2d");

            // Measure container width
            const containerWidth = pdfViewerBox.clientWidth - 16;

            // Get unscaled page
            const unscaledViewport = page.getViewport({ scale: 1 });

            // Base scale (fit-to-width at load time)
            const baseScale = containerWidth / unscaledViewport.width;

            // Final scale = base × zoomFactor
            const scale = baseScale * this.zoomFactor;

            const outputScale = window.devicePixelRatio || 1;
            const viewport = page.getViewport({ scale });

            pdfCanvas.style.width = `${viewport.width}px`;
            pdfCanvas.style.height = `${viewport.height}px`;
            pdfCanvas.width = viewport.width * outputScale;
            pdfCanvas.height = viewport.height * outputScale;

            ctx.setTransform(outputScale, 0, 0, outputScale, 0, 0);

            if (this.currentRenderTask) {
                this.currentRenderTask.cancel();
            }

            this.currentRenderTask = page.render({
                canvasContext: ctx,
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

    zoomIn() {
        this.zoomFactor += 0.25;
        this.render(this.currentPage);
    }

    zoomOut() {
        this.zoomFactor = Math.max(0.25, this.zoomFactor - 0.25);
        this.render(this.currentPage);
    }

    resetZoom() {
        this.zoomFactor = this.defaultZoomFactor; // restore original
        this.render(this.currentPage);
    }
}