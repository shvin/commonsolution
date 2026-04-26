// filepond-uploader.js (with debug logs)

function initializeFilePondUploader({
    inputSelector,
    uploadButtonSelector,
    statusAreaSelector,
    postUrl,
    onUploadComplete
}) {
    console.log("📦 Initializing FilePond uploader...");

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
    console.log("📦 Initializing single-file FilePond uploader...");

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

    console.log("✅ Setting up FilePond instance for single file...");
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

    // ✅ Handle default button upload success + auto-clear
    pond.on('processfile', (error, file) => {
        if (error) {
            console.error("❌ FilePond internal upload failed:", error);
            return;
        }

        console.log("✅ FilePond internal upload complete");

        // ✅ Delay removal so success message is visible
        setTimeout(() => {
            pond.removeFile(file.id, true);
        }, 2000); // keep it for 3 seconds

        // 🔁 Callback
        if (typeof onUploadComplete === "function") {
            console.log("🔁 Calling onUploadComplete from processfile...");
            onUploadComplete();
        }
    });

    // ✅ Manual upload button
    if (!useDefaultUploadButton && uploadButton) {
        uploadButton.addEventListener("click", function () {
            console.log("🖱️ Upload button clicked");

            const files = pond.getFiles();
            if (files.length === 0) {
                console.warn("⚠️ No file selected.");
                if (statusArea) {
                    statusArea.innerHTML = `<div class="alert alert-warning">Please select a file before uploading.</div>`;
                }
                return;
            }

            console.log("🚀 Starting upload for 1 file");
            pond.processFiles()
                .then(() => {
                    console.log("✅ File uploaded successfully");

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

function new_initializeSingleFilePondUploader({
    inputSelector,
    uploadButtonSelector,
    statusAreaSelector,
    postUrl,
    onUploadComplete,
    acceptedFileTypes
}) {
    console.log("📦 Initializing single-file FilePond uploader...");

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

    console.log("✅ Setting up FilePond instance for single file...");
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

                        // store responseText so it's available later in processfile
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

    // ✅ Handle upload success + pass server response
    pond.on('processfile', (error, file) => {
        if (error) {
            console.error("❌ FilePond internal upload failed:", error);
            return;
        }

        console.log("✅ FilePond internal upload complete");

        // ✅ Delay removal so success message is visible
        setTimeout(() => {
            pond.removeFile(file.id, true);
        }, 2000);

        // 🔁 Pass the server's JSON back into onUploadComplete
        if (typeof onUploadComplete === "function") {
            console.log("🔁 Calling onUploadComplete with response...");
            onUploadComplete(file.serverId); // serverId is set by load(xhr.responseText)
        }
    });

    // ✅ Manual upload button
    if (!useDefaultUploadButton && uploadButton) {
        uploadButton.addEventListener("click", function () {
            console.log("🖱️ Upload button clicked");

            const files = pond.getFiles();
            if (files.length === 0) {
                console.warn("⚠️ No file selected.");
                if (statusArea) {
                    statusArea.innerHTML = `<div class="alert alert-warning">Please select a file before uploading.</div>`;
                }
                return;
            }

            console.log("🚀 Starting upload for 1 file");
            pond.processFiles()
                .then(() => {
                    console.log("✅ File uploaded successfully");

                    if (statusArea) {
                        statusArea.innerHTML = `<div class="alert alert-success">✅ File uploaded successfully.</div>`;
                    }

                    // 🔁 Remove all files
                    pond.removeFiles();

                    if (typeof onUploadComplete === "function") {
                        console.log("🔁 Calling onUploadComplete (manual)...");
                        // NOTE: here file.serverId won't be available (all cleared),
                        // so best to handle result inside processfile
                        onUploadComplete();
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

