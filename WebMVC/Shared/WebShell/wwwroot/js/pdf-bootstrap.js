import * as pdfjsLib from '/_content/WebShell/lib/pdfjsOLD/pdf.mjs';
import { PdfViewer } from '/_content/WebShell/js/pdf-viewer.js';

pdfjsLib.GlobalWorkerOptions.workerSrc = '/_content/WebShell/lib/pdfjsOLD/pdf.worker.mjs?v=4682';

// Expose globally
window.pdfjsLib = pdfjsLib;
window.PdfViewer = PdfViewer;

// 🔹 Also alias onto globalThis so bare "PdfViewer" works in normal scripts
globalThis.pdfjsLib = pdfjsLib;
globalThis.PdfViewer = PdfViewer;

window.dispatchEvent(new Event('pdfjs-ready')); // optional ready signal
//console.log("✅ PdfViewer is globally available");