// JavaScript for MediaUpload component
let activeXhr = null;

export function uploadFiles(
    inputElement,
    endpointUrl,
    dotNetRef,
    antiforgeryFieldName,
    antiforgeryToken,
    fileIndices = null) {
    return new Promise((resolve, reject) => {
        if (!inputElement || !inputElement.files || inputElement.files.length === 0) {
            resolve({ uploaded: [], results: [], canceled: false });
            return;
        }

        const selectedFiles = Array.isArray(fileIndices)
            ? fileIndices.map(i => inputElement.files[i]).filter(Boolean)
            : Array.from(inputElement.files);

        if (selectedFiles.length === 0) {
            resolve({ uploaded: [], results: [], canceled: false });
            return;
        }

        // Guard against overlapping calls from the same component instance
        if (activeXhr) {
            activeXhr.abort();
            activeXhr = null;
        }

        const formData = new FormData();

        if (antiforgeryFieldName && antiforgeryToken) {
            formData.append(antiforgeryFieldName, antiforgeryToken);
        }

        for (const file of selectedFiles) {
            formData.append("files", file);
        }

        const xhr = new XMLHttpRequest();
        activeXhr = xhr;
        xhr.open("POST", endpointUrl, true);

        const cleanup = () => {
            if (activeXhr === xhr) {
                activeXhr = null;
            }
            inputElement.value = "";
        };

        xhr.upload.onprogress = (event) => {
            if (event.lengthComputable && dotNetRef) {
                const percent = Math.round((event.loaded / event.total) * 100);
                dotNetRef.invokeMethodAsync("ReportUploadProgress", percent);
            }
        };

        xhr.onload = () => {
            cleanup();

            if (xhr.status >= 200 && xhr.status < 300) {
                try {
                    const data = JSON.parse(xhr.responseText);
                    resolve({
                        uploaded: data.uploaded ?? [],
                        results: data.results ?? [],
                        canceled: false
                    });
                } catch {
                    reject(new Error("Server returned invalid JSON."));
                }
            } else {
                reject(new Error(xhr.responseText || `Upload failed with status ${xhr.status}.`));
            }
        };

        xhr.onabort = () => {
            cleanup();
            resolve({ uploaded: [], results: [], canceled: true });
        };

        xhr.onerror = () => {
            cleanup();
            reject(new Error("Network error occurred during upload."));
        };

        xhr.send(formData);
    });
}

export function cancelUpload() {
    if (activeXhr) {
        activeXhr.abort();
        activeXhr = null;
    }
}