// filepond-uploader.js (with debug logs)

function initializeFilePondUploader({
    inputSelector,
    uploadButtonSelector,
    statusAreaSelector,
    postUrl,
    onUploadComplete
}) {
    //console.log("📦 Initializing FilePond uploader...");

    if (!inputSelector || !postUrl) {
        console.error("❌ inputSelector and postUrl are required.");
        return;
    }

    const fileInput = document.querySelector(inputSelector);
    const uploadButton = document.querySelector(uploadButtonSelector);
    const statusArea = statusAreaSelector ? document.querySelector(statusAreaSelector) : null;

    if (!fileInput) {
        console.error(`❌ No element found for selector: ${inputSelector}`);
        return;
    }

    if (!uploadButton) {
        console.warn(`⚠️ No upload button found for selector: ${uploadButtonSelector}`);
    }

    console.log("✅ Setting up FilePond instance...");
    const pond = FilePond.create(fileInput, {
        credits: false,
        allowMultiple: true,
        instantUpload: false,
        allowRevert: false,
        allowProcess: false, // disables the file-level upload icon
        server: {
            process: (fieldName, file, metadata, load, error, progress, abort) => {
                console.log(`📤 Uploading file: ${file.name}`);

                const formData = new FormData();
                formData.append("files", file);

                const xhr = new XMLHttpRequest();
                xhr.open("POST", postUrl);

                xhr.upload.onprogress = (e) => {
                    if (e.lengthComputable) {
                        progress(e.lengthComputable, e.loaded, e.total);
                        console.log(`⏳ Progress: ${Math.round((e.loaded / e.total) * 100)}%`);
                    }
                };

                xhr.onload = () => {
                    if (xhr.status >= 200 && xhr.status < 300) {
                        console.log("✅ Upload complete:", xhr.responseText);
                        load(xhr.responseText);
                    } else {
                        console.error("❌ Upload failed (server returned non-200):", xhr.status);
                        error("❌ Upload failed");
                    }
                };

                xhr.onerror = () => {
                    console.error("❌ Upload error occurred.");
                    error("❌ Upload error");
                };

                xhr.onabort = () => {
                    console.warn("⚠️ Upload aborted.");
                    abort();
                };

                xhr.send(formData);

                return {
                    abort: () => {
                        console.warn("⚠️ Aborting upload...");
                        xhr.abort();
                        abort();
                    }
                };
            }
        }
    });

    if (uploadButton) {
        uploadButton.addEventListener("click", function () {
            console.log("🖱️ Upload button clicked");

            const files = pond.getFiles();
            if (files.length === 0) {
                console.warn("⚠️ No files selected.");
                if (statusArea) {
                    statusArea.innerHTML = `<div class="alert alert-warning">Please select files before uploading.</div>`;
                }
                return;
            }

            console.log("🚀 Starting file upload for", files.length, "file(s)");
            pond.processFiles()
                .then(() => {
                    console.log("✅ All files uploaded successfully");

                    if (statusArea) {
                        statusArea.innerHTML = `<div class="alert alert-success">✅ All files uploaded successfully.</div>`;
                    }

                    pond.removeFiles();

                    if (typeof onUploadComplete === "function") {
                        console.log("🔁 Calling onUploadComplete...");
                        onUploadComplete();
                    } else {
                        console.log("ℹ️ No onUploadComplete callback provided.");
                    }
                })
                .catch(() => {
                    console.error("❌ One or more uploads failed.");
                    if (statusArea) {
                        statusArea.innerHTML = `<div class="alert alert-danger">❌ One or more uploads failed.</div>`;
                    }
                });
        });
    }

    return pond;
}

function initializeSingleFilePondUploader({
    inputSelector,
    uploadButtonSelector,
    statusAreaSelector,
    postUrl,
    onUploadComplete,
    acceptedFileTypes
}) {
    //console.log("📦 Initializing single-file FilePond uploader...");

    if (!inputSelector || !postUrl) {
        console.error("❌ inputSelector and postUrl are required.");
        return;
    }

    const fileInput = document.querySelector(inputSelector);
    const uploadButton = uploadButtonSelector ? document.querySelector(uploadButtonSelector) : null;
    const statusArea = statusAreaSelector ? document.querySelector(statusAreaSelector) : null;

    if (!fileInput) {
        console.error(`❌ No element found for selector: ${inputSelector}`);
        return;
    }

    if (uploadButtonSelector && !uploadButton) {
        console.warn(`⚠️ No upload button found for selector: ${uploadButtonSelector}`);
    }

    const useDefaultUploadButton = !uploadButtonSelector;

    //console.log("✅ Setting up FilePond instance for single file...");
    const pond = FilePond.create(fileInput, {
        credits: false,
        allowMultiple: false,
        instantUpload: false,
        allowRevert: false,
        allowProcess: useDefaultUploadButton,
        acceptedFileTypes: acceptedFileTypes || null,
        labelIdle: `
            <div class="upload-icon"><i class="fas fa-cloud-upload-alt"></i></div>
            <div>Drag & Drop your files or <span class="filepond--label-action">Browse</span></div>
            `,
        labelFileTypeNotAllowed: '❌ File type not allowed.',
        fileValidateTypeLabelExpectedTypes: 'Allowed: {allTypes}',

        server: {
            process: (fieldName, file, metadata, load, error, progress, abort) => {
                //console.log(`📤 Uploading file: ${file.name}`);

                const formData = new FormData();
                formData.append("files", file);

                const xhr = new XMLHttpRequest();
                xhr.open("POST", postUrl);

                xhr.upload.onprogress = (e) => {
                    if (e.lengthComputable) {
                        progress(e.lengthComputable, e.loaded, e.total);
                        //console.log(`⏳ Progress: ${Math.round((e.loaded / e.total) * 100)}%`);
                    }
                };

                xhr.onload = () => {
                    if (xhr.status >= 200 && xhr.status < 300) {
                        //console.log("✅ Upload complete:", xhr.responseText);
                        load(xhr.responseText);
                    } else {
                        console.error("❌ Upload failed (server returned non-200):", xhr.status);
                        error("❌ Upload failed");
                    }
                };

                xhr.onerror = () => {
                    console.error("❌ Upload error occurred.");
                    error("❌ Upload error");
                };

                xhr.onabort = () => {
                    console.warn("⚠️ Upload aborted.");
                    abort();
                };

                xhr.send(formData);

                return {
                    abort: () => {
                        console.warn("⚠️ Aborting upload...");
                        xhr.abort();
                        abort();
                    }
                };
            }
        }
    });

    // ✅ Handle default button upload success + auto-clear
    pond.on('processfile', (error, file) => {
        if (error) {
            console.error("❌ FilePond internal upload failed:", error);
            return;
        }

        //console.log("✅ FilePond internal upload complete");

        // ✅ Delay removal so success message is visible
        setTimeout(() => {
            pond.removeFile(file.id, true);
        }, 2000); // keep it for 3 seconds

        // 🔁 Callback
        if (typeof onUploadComplete === "function") {
            //console.log("🔁 Calling onUploadComplete from processfile...");
            onUploadComplete();
        }
    });

    // ✅ Manual upload button
    if (!useDefaultUploadButton && uploadButton) {
        uploadButton.addEventListener("click", function () {
            //console.log("🖱️ Upload button clicked");

            const files = pond.getFiles();
            if (files.length === 0) {
                console.warn("⚠️ No file selected.");
                if (statusArea) {
                    statusArea.innerHTML = `<div class="alert alert-warning">Please select a file before uploading.</div>`;
                }
                return;
            }

            //console.log("🚀 Starting upload for 1 file");
            pond.processFiles()
                .then(() => {
                    //console.log("✅ File uploaded successfully");

                    if (statusArea) {
                        statusArea.innerHTML = `<div class="alert alert-success">✅ File uploaded successfully.</div>`;
                    }

                    // 🔁 Remove all files
                    pond.removeFiles();

                    if (typeof onUploadComplete === "function") {
                        console.log("🔁 Calling onUploadComplete...");
                        onUploadComplete();
                    } else {
                        console.log("ℹ️ No onUploadComplete callback provided.");
                    }
                })
                .catch(() => {
                    console.error("❌ Upload failed.");
                    if (statusArea) {
                        statusArea.innerHTML = `<div class="alert alert-danger">❌ Upload failed.</div>`;
                    }
                });
        });
    }

    return pond;
}

function initializeSingleFilePondUploader2Storage({
    inputSelector,
    uploadButtonSelector,
    statusAreaSelector,
    getUploadUrl,          // REQUIRED
    onPostUpload,          // OPTIONAL (called after Azure upload)
    onUploadComplete,      // OPTIONAL (UI refresh etc.)
    acceptedFileTypes
}) {

    if (!inputSelector || !getUploadUrl) {
        console.error("❌ inputSelector and getUploadUrl are required.");
        return;
    }

    const fileInput = document.querySelector(inputSelector);
    const uploadButton = uploadButtonSelector
        ? document.querySelector(uploadButtonSelector)
        : null;

    const statusArea = statusAreaSelector
        ? document.querySelector(statusAreaSelector)
        : null;

    if (!fileInput) {
        console.error(`❌ No element found for selector: ${inputSelector}`);
        return;
    }

    const useDefaultUploadButton = !uploadButtonSelector;

    const pond = FilePond.create(fileInput, {
        credits: false,
        allowMultiple: false,
        instantUpload: false,
        allowRevert: false,
        allowProcess: useDefaultUploadButton,
        acceptedFileTypes: acceptedFileTypes || null,

        labelIdle: `
            <div class="dz"
                <div class="dz-idle">
                    <div class="dz-icon-wrap">📁</div>
                    <div class="dz-headline">Drop your document here</div>
                    <div class="dz-sub">Or click to browse from your computer/ device.</div>
                    <div class="dz-tags">
                    <span class="dz-tag">📄 DOCX</span>
                    <span class="dz-tag">📕 PDF</span>
                    </div>
                </div>
            </div>
        `,
        labelFileTypeNotAllowed: "❌ File type not allowed.",
        fileValidateTypeLabelExpectedTypes: "Allowed: {allTypes}",

        server: {
            process: async (fieldName, file, metadata, load, error, progress, abort) => {

                let sasUrl;

                try {
                    // ✅ Generate SAS only when upload starts
                    sasUrl = await getUploadUrl(file);
                } catch (err) {
                    console.error("❌ Failed to get SAS URL", err);
                    error("Failed to get upload URL");
                    return;
                }

                const xhr = new XMLHttpRequest();
                xhr.open("PUT", sasUrl);

                xhr.setRequestHeader("x-ms-blob-type", "BlockBlob");
                xhr.setRequestHeader("Content-Type", file.type);

                xhr.upload.onprogress = (e) => {
                    if (e.lengthComputable) {
                        progress(true, e.loaded, e.total);
                    }
                };

                xhr.onload = () => {
                    if (xhr.status >= 200 && xhr.status < 300) {

                        // pass upload result forward
                        load(JSON.stringify({
                            fileName: file.name,
                            size: file.size
                        }));

                    } else {
                        console.error("❌ Azure upload failed", xhr.responseText);
                        error("Upload failed");
                    }
                };

                xhr.onerror = () => error("Upload error");

                xhr.send(file);

                return {
                    abort: () => {
                        xhr.abort();
                        abort();
                    }
                };
            }
        }
    });

    // ============================================================
    // AFTER FILE SUCCESSFULLY UPLOADED TO AZURE
    // ============================================================

    pond.on("processfile", async (error, file) => {

        if (error) {
            console.error("❌ FilePond upload failed:", error);
            return;
        }

        let uploadResult = {};
        try {
            uploadResult = JSON.parse(file.serverId);
        } catch { }

        try {
            // ✅ Call post-upload handler (AttachDocument etc.)
            if (typeof onPostUpload === "function") {
                await onPostUpload(uploadResult, file);
            }

            if (typeof onUploadComplete === "function") {
                onUploadComplete();
            }

            if (statusArea) {
                statusArea.innerHTML =
                    `<div class="alert alert-success">✅ File uploaded successfully.</div>`;
            }

        } catch (ex) {
            console.error("❌ Post upload failed:", ex);

            if (statusArea) {
                statusArea.innerHTML =
                    `<div class="alert alert-danger">❌ Post upload processing failed.</div>`;
            }
        }

        // Remove file after short delay
        setTimeout(() => {
            pond.removeFile(file.id, true);
        }, 2000);
    });

    // ============================================================
    // MANUAL UPLOAD BUTTON SUPPORT
    // ============================================================

    if (!useDefaultUploadButton && uploadButton) {

        uploadButton.addEventListener("click", function () {

            const files = pond.getFiles();

            if (files.length === 0) {
                if (statusArea) {
                    statusArea.innerHTML =
                        `<div class="alert alert-warning">Please select a file before uploading.</div>`;
                }
                return;
            }

            pond.processFiles().catch(() => {
                if (statusArea) {
                    statusArea.innerHTML =
                        `<div class="alert alert-danger">❌ Upload failed.</div>`;
                }
            });
        });
    }

    return pond;
}

function initializeSingleFilePondUploader2Storage_v2({
    inputSelector,
    uploadButtonSelector,
    statusAreaSelector,
    getUploadUrl,          // REQUIRED
    onPostUpload,          // OPTIONAL (called after Azure upload)
    onUploadComplete,      // OPTIONAL (UI refresh etc.)
    acceptedFileTypes,
    labelHeadlineText,
    labelSubText,
    fileTags
}) {

    if (!inputSelector || !getUploadUrl) {
        console.error("❌ inputSelector and getUploadUrl are required.");
        return;
    }

    const fileInput = document.querySelector(inputSelector);
    const uploadButton = uploadButtonSelector
        ? document.querySelector(uploadButtonSelector)
        : null;

    const statusArea = statusAreaSelector
        ? document.querySelector(statusAreaSelector)
        : null;

    if (!fileInput) {
        console.error(`❌ No element found for selector: ${inputSelector}`);
        return;
    }

    const useDefaultUploadButton = !uploadButtonSelector;

    // 1. Set default values if nothing is passed
    const headlineText = labelHeadlineText || "Drag & Drop your document here";
    const subText = labelSubText || "We'll extract and analyse clauses automatically.";
    const tagsArray = fileTags || ['📄 DOCX', '📕 PDF'];

    // 2. Map the array into HTML spans dynamically
    const tagsHtml = tagsArray.length > 0
        ? `<div class="dz-tags">${tagsArray.map(tag => `<span class="dz-tag">${tag}</span>`).join('')}</div>`
        : ''; // Hide the tags container completely if the array is empty

    const pond = FilePond.create(fileInput, {
        credits: false,
        allowMultiple: false,
        instantUpload: false,
        allowRevert: false,
        allowProcess: useDefaultUploadButton,

        allowFileTypeValidation: true, // ✅ IMPORTANT

        ...(acceptedFileTypes ? { acceptedFileTypes } : {}), // ✅ no null

        labelIdle: `
            <div class="dz">
                <div class="dz-idle">
                    <div class="dz-icon-wrap">📁</div>
                    <div class="dz-headline">${headlineText}</div>
                    <div class="dz-sub">${subText}</div>
                    ${tagsHtml}
                </div>
            </div>
        `,
        labelFileTypeNotAllowed: "❌ File type not allowed.",
        fileValidateTypeLabelExpectedTypes: "Allowed: {allTypes}",

        // Add this function right here to guarantee .docx files are accepted!
        fileValidateTypeDetectType: (source, type) => new Promise((resolve, reject) => {
            // If it's a docx file, force the correct MIME type
            if (/\.docx$/i.test(source.name)) {
                resolve('application/vnd.openxmlformats-officedocument.wordprocessingml.document');
            } else {
                resolve(type); // Otherwise return what the browser found
            }
        }),

        server: {
            process: async (fieldName, file, metadata, load, error, progress, abort) => {

                let sasUrl;

                try {
                    // ✅ Generate SAS only when upload starts
                    sasUrl = await getUploadUrl(file);
                } catch (err) {
                    console.error("❌ Failed to get SAS URL", err);
                    error("Failed to get upload URL");
                    return;
                }

                const xhr = new XMLHttpRequest();
                xhr.open("PUT", sasUrl);

                xhr.setRequestHeader("x-ms-blob-type", "BlockBlob");
                xhr.setRequestHeader("Content-Type", file.type);

                xhr.upload.onprogress = (e) => {
                    if (e.lengthComputable) {
                        progress(true, e.loaded, e.total);
                    }
                };

                xhr.onload = () => {
                    if (xhr.status >= 200 && xhr.status < 300) {

                        // pass upload result forward
                        load(JSON.stringify({
                            fileName: file.name,
                            size: file.size
                        }));

                    } else {
                        console.error("❌ Azure upload failed", xhr.responseText);
                        error("Upload failed");
                    }
                };

                xhr.onerror = () => error("Upload error");

                xhr.send(file);

                return {
                    abort: () => {
                        xhr.abort();
                        abort();
                    }
                };
            }
        }
    });

    //console.log("FilePond options:", pond);

    // ============================================================
    // AFTER FILE SUCCESSFULLY UPLOADED TO AZURE
    // ============================================================

    pond.on("processfile", async (error, file) => {

        if (error) {
            console.error("❌ FilePond upload failed:", error);
            return;
        }

        let uploadResult = {};
        try {
            uploadResult = JSON.parse(file.serverId);
        } catch { }

        try {
            // ✅ Call post-upload handler (AttachDocument etc.)
            if (typeof onPostUpload === "function") {
                await onPostUpload(uploadResult, file);
            }

            if (typeof onUploadComplete === "function") {
                onUploadComplete();
            }

            if (statusArea) {
                statusArea.innerHTML =
                    `<div class="alert alert-success">✅ File uploaded successfully.</div>`;
            }

        } catch (ex) {
            console.error("❌ Post upload failed:", ex);

            if (statusArea) {
                statusArea.innerHTML =
                    `<div class="alert alert-danger">❌ Post upload processing failed.</div>`;
            }
        }

        // Remove file after short delay
        setTimeout(() => {
            pond.removeFile(file.id, true);
        }, 2000);
    });

    // ============================================================
    // MANUAL UPLOAD BUTTON SUPPORT
    // ============================================================

    if (!useDefaultUploadButton && uploadButton) {

        uploadButton.addEventListener("click", function () {

            const files = pond.getFiles();

            if (files.length === 0) {
                if (statusArea) {
                    statusArea.innerHTML =
                        `<div class="alert alert-warning">Please select a file before uploading.</div>`;
                }
                return;
            }

            pond.processFiles().catch(() => {
                if (statusArea) {
                    statusArea.innerHTML =
                        `<div class="alert alert-danger">❌ Upload failed.</div>`;
                }
            });
        });
    }

    return pond;
}