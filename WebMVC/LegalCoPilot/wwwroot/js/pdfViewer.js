// wwwroot/js/pdfViewer.js

// --- START quick diagnostics patch ---
// Add this at the very top to confirm the module file is actually loaded
(function () {
    try {
        console.log("[PdfViewer:module] loaded:", { location: window.location.href, time: new Date().toISOString() });
        console.log("[PdfViewer:diagnostic] pdfjsLib present?", !!window.pdfjsLib);
        if (window.pdfjsLib && window.pdfjsLib.GlobalWorkerOptions) {
            console.log("[PdfViewer:diagnostic] pdfjsLib.GlobalWorkerOptions.workerSrc =", window.pdfjsLib.GlobalWorkerOptions.workerSrc);
        }
        if (window.PdfViewer) {
            console.log("[PdfViewer:diagnostic] window.PdfViewer already exists (this module may overwrite it)");
        } else {
            console.log("[PdfViewer:diagnostic] window.PdfViewer not yet defined (will be defined by this module)");
        }
    } catch (e) {
        console.error("[PdfViewer:diagnostic] init error", e);
    }
})();
// --- END quick diagnostics patch ---


(function (global) {
    if (!global) return;
    const instances = {};

    // small logger helper which prefixes logs for easier filtering
    function makeLog(rootId, ...args) {
        // If rootId not provided, use generic prefix
        const prefix = rootId ? `[PdfViewer:${rootId}]` : "[PdfViewer]";
        console.log(prefix, ...args);
    }

    // Helper to set pdfjs worker if not already set
    function ensurePdfWorker(workerUrl) {
        if (window.pdfjsLib && window.pdfjsLib.GlobalWorkerOptions) {
            if (workerUrl) window.pdfjsLib.GlobalWorkerOptions.workerSrc = workerUrl;
            // else assume user set it already
        } else {
            console.warn("pdfjsLib not found. Make sure to include pdf.js before pdfViewer.js");
        }
    }

    function create(rootId, options = {}) {
        const root = document.getElementById(rootId);
        if (!root) {
            console.error("PdfViewer root not found:", rootId);
            return;
        }

        makeLog(rootId, "create() called", { options });

        // Find elements inside the partial using data attributes
        //const canvas = root.querySelector('[data-attr="canvas"]');
        const pdfViewerBox = document.getElementById('pdfViewerBox');
        const canvas = document.getElementById('pdfCanvas');

        const fileInput = root.querySelector('[data-attr="fileInput"]');
        const pageNumSpan = root.querySelector('[data-attr="pageNum"]');
        const pageCountSpan = root.querySelector('[data-attr="pageCount"]');
        const prevBtn = root.querySelector('[data-action="prev"]');
        const nextBtn = root.querySelector('[data-action="next"]');

        // New: download & print buttons (optional)
        const downloadBtn = root.querySelector('[data-action="download"]');
        const printBtn = root.querySelector('[data-action="print"]');

        if (!canvas || !canvas.getContext) {
            console.error("Canvas element missing or unsupported for instance", rootId);
            return;
        }

        const ctx = canvas.getContext('2d');

        let pdfDoc = null;
        let currentPage = 1;
        let totalPages = 0;
        let currentRenderTask = null;
        let initialScale = typeof options.initialScale === 'number' ? options.initialScale : null;

        // Cache the last fetched ArrayBuffer so downloads/prints work even if original URL is cross-origin
        let lastFetchedBuffer = null;
        // Keep the last used URL to fall back to direct-link behavior
        let lastUrl = options.pdfUrl || null;

        // Promise for a currently-running load to dedupe concurrent calls
        let currentLoadPromise = null;

        // ---- START: robust async renderPage to avoid concurrent-render error ----
        async function renderPage(pageNum) {
            if (!pdfDoc) {
                makeLog(rootId, "renderPage called but pdfDoc is null");
                return;
            }
            makeLog(rootId, "renderPage()", pageNum);

            try {
                const page = await pdfDoc.getPage(pageNum);
                makeLog(rootId, "getPage -> success", pageNum);

                // container width minus some padding
                const containerWidth = Math.max(100, root.clientWidth - 16);

                // Get unscaled page dimensions
                const unscaledViewport = page.getViewport({ scale: 1 });

                // Compute scale so PDF fits container width exactly (unless initialScale provided)
                const usedScale = (initialScale !== null && typeof initialScale === 'number')
                    ? initialScale
                    : (containerWidth / unscaledViewport.width);

                makeLog(rootId, "viewport sizes", { unscaledWidth: unscaledViewport.width, containerWidth, usedScale });

                const viewport = page.getViewport({ scale: usedScale });

                // set canvas size BEFORE starting render
                canvas.width = viewport.width;
                canvas.height = viewport.height;

                const renderContext = {
                    canvasContext: ctx,
                    viewport: viewport
                };

                // If a render task is already running, cancel it and wait for it to settle
                if (currentRenderTask && currentRenderTask.cancel) {
                    try {
                        makeLog(rootId, "cancelling current renderTask");
                        currentRenderTask.cancel();
                        // Wait for promise to settle (either resolved or rejected)
                        await currentRenderTask.promise.catch(err => {
                            // expected if it was cancelled; log for debugging
                            if (err && err.name === 'RenderingCancelledException') {
                                makeLog(rootId, "previous renderTask cancelled (settled).");
                            } else {
                                makeLog(rootId, "previous renderTask rejected during cancel:", err);
                            }
                        });
                    } catch (e) {
                        // ignore cancellation errors but log
                        makeLog(rootId, "error while awaiting cancelled renderTask", e);
                    } finally {
                        // clear reference — we'll replace with the new one below
                        currentRenderTask = null;
                    }
                }

                // Start a new render task
                currentRenderTask = page.render(renderContext);

                // Wait for the render to finish and update UI
                try {
                    await currentRenderTask.promise;
                    currentRenderTask = null;
                    if (pageNumSpan) pageNumSpan.textContent = pageNum;
                    makeLog(rootId, "render finished", pageNum);
                } catch (err) {
                    // If the render was cancelled, pdf.js throws RenderingCancelledException
                    if (err && err.name === 'RenderingCancelledException') {
                        makeLog(rootId, "render cancelled for page", pageNum);
                    } else {
                        makeLog(rootId, "Render error:", err);
                    }
                    currentRenderTask = null;
                }
            } catch (err) {
                makeLog(rootId, "getPage error:", err);
            }
        }
        // ---- END: robust async renderPage ----

        function loadPdfObject(pdf) {
            makeLog(rootId, "loadPdfObject", { numPages: pdf.numPages });
            pdfDoc = pdf;
            totalPages = pdf.numPages || 0;
            if (pageCountSpan) pageCountSpan.textContent = totalPages;

            // If currentPage is already set to a valid page within the new pdf, keep it.
            // Otherwise default to page 1.
            if (typeof currentPage !== 'number' || currentPage < 1 || currentPage > totalPages) {
                currentPage = 1;
            }

            renderPage(currentPage);

            hideLoading();
        }

        // Use fetch-based loader for better diagnostics & to handle credentials/same-origin
        async function loadUrl(url) {
            makeLog(rootId, "loadUrl()", url);

            // normalize empty / falsy url
            if (!url) {
                makeLog(rootId, "No url provided to loadUrl");
                return;
            }

            // If the same URL is already being loaded, return the in-flight promise
            if (currentLoadPromise && lastUrl === url) {
                makeLog(rootId, "loadUrl: duplicate request for same URL while loading — reusing promise", url);
                return currentLoadPromise;
            }

            showLoading();

            lastUrl = url;
            lastFetchedBuffer = null; // reset until fetch completes

            if (!window.pdfjsLib) {
                makeLog(rootId, "ERROR: pdfjsLib missing");
                return;
            }

            // create a controlled promise for this load
            currentLoadPromise = (async () => {
                try {
                    const resp = await fetch(url, { method: 'GET', credentials: 'same-origin' });
                    makeLog(rootId, "fetch response", { status: resp.status, ok: resp.ok, url: resp.url });
                    const contentType = resp.headers.get('content-type');
                    makeLog(rootId, "response headers", { 'content-type': contentType });

                    if (!resp.ok) {
                        makeLog(rootId, "ERROR: fetch not ok", resp.status, resp.statusText);
                        currentLoadPromise = null;
                        return;
                    }

                    const buffer = await resp.arrayBuffer();
                    lastFetchedBuffer = buffer;
                    makeLog(rootId, "fetched arrayBuffer", "bytes:", buffer.byteLength);

                    // Pass the buffer to pdf.js loader
                    loadArrayBuffer(buffer);
                } catch (err) {
                    makeLog(rootId, "fetch error", err);

                    // fallback: try to let pdf.js load via url (may be cross-origin)
                    try {
                        makeLog(rootId, "Attempting pdfjs getDocument(url) fallback");
                        const loadingTask = window.pdfjsLib.getDocument(url);
                        loadingTask.promise.then(loadPdfObject).catch(e => makeLog(rootId, "getDocument(url) fallback error", e));
                    } catch (e) {
                        makeLog(rootId, "fallback getDocument call error", e);
                    }
                } finally {
                    // clear in-flight marker so future loads can proceed
                    currentLoadPromise = null;
                }
            })();

            return currentLoadPromise;
        }

        function loadArrayBuffer(buffer) {
            makeLog(rootId, "loadArrayBuffer", "byteLength=", buffer?.byteLength);
            if (!window.pdfjsLib) {
                makeLog(rootId, "ERROR: pdfjsLib missing");
                return;
            }
            try {
                const loadingTask = window.pdfjsLib.getDocument({ data: buffer });
                loadingTask.promise.then(pdf => {
                    makeLog(rootId, "getDocument -> resolved", { numPages: pdf.numPages });
                    loadPdfObject(pdf);
                }).catch(err => {
                    makeLog(rootId, "getDocument -> ERROR", err);
                });
            } catch (err) {
                makeLog(rootId, "loadArrayBuffer error", err);
            }
        }

        function loadFile(file) {
            makeLog(rootId, "loadFile", file && file.name);
            const reader = new FileReader();
            reader.onload = function () {
                const typed = new Uint8Array(this.result);
                loadArrayBuffer(typed);
            };
            reader.readAsArrayBuffer(file);
        }

        // Download helper: tries to use fetched buffer (same-origin) else falls back to link click
        async function downloadPdf(filename) {
            makeLog(rootId, "downloadPdf()", { filename });
            // prefer lastFetchedBuffer (exact bytes we loaded)
            if (lastFetchedBuffer) {
                try {
                    const blob = new Blob([lastFetchedBuffer], { type: 'application/pdf' });
                    const url = URL.createObjectURL(blob);
                    const a = document.createElement('a');
                    a.href = url;
                    a.download = filename || 'document.pdf';
                    document.body.appendChild(a);
                    a.click();
                    a.remove();
                    setTimeout(() => URL.revokeObjectURL(url), 1000);
                    makeLog(rootId, "download initiated from blob");
                    return;
                } catch (e) {
                    makeLog(rootId, "download from buffer failed, falling back", e);
                }
            }

            // fallback: try to download via direct link (may be blocked by CORS)
            if (lastUrl) {
                try {
                    const a = document.createElement('a');
                    a.href = lastUrl;
                    a.download = filename || 'document.pdf';
                    document.body.appendChild(a);
                    a.click();
                    a.remove();
                    makeLog(rootId, "download initiated via direct link");
                    return;
                } catch (e) {
                    makeLog(rootId, "direct link download failed", e);
                }
            }

            makeLog(rootId, "downloadPdf: nothing to download");
        }

        // Print helper: tries to fetch bytes and print via hidden iframe using blob URL
        async function printPdf() {
            makeLog(rootId, "printPdf()");
            // prefer lastFetchedBuffer
            if (lastFetchedBuffer) {
                try {
                    const blob = new Blob([lastFetchedBuffer], { type: 'application/pdf' });
                    const blobUrl = URL.createObjectURL(blob);
                    makeLog(rootId, "print: created blob URL", blobUrl);

                    const iframe = document.createElement('iframe');
                    iframe.style.display = 'none';
                    iframe.src = blobUrl;
                    document.body.appendChild(iframe);

                    iframe.onload = function () {
                        try {
                            // some browsers require a short delay
                            setTimeout(() => {
                                try {
                                    iframe.contentWindow.focus();
                                    iframe.contentWindow.print();
                                    makeLog(rootId, "print invoked via blob iframe");
                                } catch (e) {
                                    makeLog(rootId, "print invocation error", e);
                                }
                            }, 250);
                        } catch (e) {
                            makeLog(rootId, "iframe onload handler error", e);
                        } finally {
                            // cleanup after some delay to allow print dialog to appear
                            setTimeout(() => {
                                try { document.body.removeChild(iframe); } catch (e) { /* ignore */ }
                                try { URL.revokeObjectURL(blobUrl); } catch (e) { /* ignore */ }
                            }, 3000);
                        }
                    };

                    return;
                } catch (e) {
                    makeLog(rootId, "print from buffer failed, falling back", e);
                }
            }

            // fallback: open direct url in new tab and attempt print (user may have to confirm)
            if (lastUrl) {
                try {
                    const w = window.open(lastUrl, '_blank');
                    if (w) {
                        makeLog(rootId, "print: opened PDF in new tab; will attempt to print");
                        // attempt to print when loaded (may be blocked by cross-origin)
                        w.onload = function () {
                            try { w.focus(); w.print(); } catch (e) { makeLog(rootId, "print new-tab error", e); }
                        };
                    } else {
                        makeLog(rootId, "print: window.open blocked by popup blocker");
                    }
                    return;
                } catch (e) {
                    makeLog(rootId, "print direct url failed", e);
                }
            }

            makeLog(rootId, "printPdf: nothing to print");
        }

        // Wiring up toolbar
        if (prevBtn) {
            prevBtn.addEventListener('click', function () {
                if (currentPage <= 1) return;
                currentPage--;
                renderPage(currentPage);
            });
        }

        if (nextBtn) {
            nextBtn.addEventListener('click', function () {
                if (!pdfDoc || currentPage >= totalPages) return;
                currentPage++;
                renderPage(currentPage);
            });
        }

        if (fileInput) {
            fileInput.addEventListener('change', function (evt) {
                const f = (evt.target.files && evt.target.files[0]) || null;
                if (f) loadFile(f);
            });
        }

        // download / print button wiring
        if (downloadBtn) {
            downloadBtn.addEventListener('click', function () {
                // try to derive a filename from URL if possible
                let filename = 'document.pdf';
                try {
                    if (lastUrl) {
                        const u = new URL(lastUrl, window.location.href);
                        const path = u.pathname;
                        const parts = path.split('/');
                        const maybe = parts[parts.length - 1];
                        if (maybe) filename = decodeURIComponent(maybe);
                    }
                } catch (e) { /* ignore */ }
                downloadPdf(filename);
            });
        }

        if (printBtn) {
            printBtn.addEventListener('click', function () {
                printPdf();
            });
        }

        // Resize observer: re-render current page when container width changes
        let ro = null;
        try {
            ro = new ResizeObserver(() => {
                if (pdfDoc) renderPage(currentPage);
            });
            ro.observe(root);
        } catch (e) {
            // ResizeObserver not available -> ignore
            makeLog(rootId, "ResizeObserver not available", e);
        }

        // NEW: expose goTo on the instance so external callers can jump directly
        function goTo(pageNum) {
            try {
                if (!pdfDoc) {
                    makeLog(rootId, "goTo called but pdfDoc not loaded yet. Will wait and retry.");
                    // Wait until pdfDoc is loaded, then try again
                    let tries = 0;
                    const id = setInterval(() => {
                        tries++;
                        if (pdfDoc) {
                            clearInterval(id);
                            // clamp page
                            const p = Math.max(1, Math.min(pageNum, pdfDoc.numPages || totalPages || pageNum));
                            currentPage = p;
                            renderPage(currentPage);
                        } else if (tries > 100) { // ~10s timeout
                            clearInterval(id);
                            makeLog(rootId, "goTo timeout: pdfDoc never loaded");
                        }
                    }, 100);
                    return;
                }
                const p = Math.max(1, Math.min(pageNum, pdfDoc.numPages || totalPages || pageNum));
                currentPage = p;
                renderPage(currentPage);
            } catch (e) {
                makeLog(rootId, "goTo error", e);
            }
        }

        return {
            loadUrl,
            loadFile,
            downloadPdf,
            printPdf,
            goTo, // <-- exposed here
            destroy: function () {
                if (ro) try { ro.disconnect(); } catch (e) { makeLog(rootId, "ro.disconnect error", e); }
                if (currentRenderTask && currentRenderTask.cancel) try { currentRenderTask.cancel(); } catch (e) { makeLog(rootId, "cancel error", e); }
                pdfDoc = null;
                lastFetchedBuffer = null;
                delete instances[rootId];
                makeLog(rootId, "destroyed instance");
            }
        };
    }

    // Public API
    global.PdfViewer = {
        init: function (rootId, options) {
            options = options || {};
            ensurePdfWorker(options.workerSrc || null);
            if (instances[rootId]) {
                // If already created, optionally reload
                if (options.pdfUrl) {
                    makeLog(rootId, "instance exists - loading new url", options.pdfUrl);
                    instances[rootId].loadUrl(options.pdfUrl);
                }
                return instances[rootId];
            }
            const inst = create(rootId, options);
            if (inst) instances[rootId] = inst;
            if (options.pdfUrl && inst && typeof inst.loadUrl === 'function') {
                // Attempt to load using fetch-based loader
                inst.loadUrl(options.pdfUrl);
            }
            return inst;
        },
        setWorkerSrc: function (workerUrl) {
            ensurePdfWorker(workerUrl);
        },
        getInstance: function (rootId) {
            return instances[rootId];
        }
    };
})(window);
