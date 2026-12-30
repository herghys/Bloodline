window.familyTreeInterop = {
    downloadJson: function (filename, content) {
        const blob = new Blob([content], { type: "application/json;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        URL.revokeObjectURL(url);
    },
    downloadBytes: function (filename, base64, mimeType) {
        const binary = atob(base64);
        const bytes = new Uint8Array(binary.length);
        for (let i = 0; i < binary.length; i++) {
            bytes[i] = binary.charCodeAt(i);
        }
        const blob = new Blob([bytes], { type: mimeType || "application/octet-stream" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        URL.revokeObjectURL(url);
    },
    saveLocal: function (key, value) {
        try {
            localStorage.setItem(key, value);
        } catch {
            // Storage quota exceeded or blocked.
        }
    },
    loadLocal: function (key) {
        try {
            return localStorage.getItem(key);
        } catch {
            return null;
        }
    },
    reloadPage: function () {
        location.reload();
    },
    registerUndoRedo: function (dotNetRef) {
        if (window._bloodlineUndoHandler) {
            window.removeEventListener("keydown", window._bloodlineUndoHandler);
        }
        window._bloodlineUndoHandler = function (e) {
            const tag = (e.target && e.target.tagName) ? e.target.tagName.toUpperCase() : "";
            if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") return;
            if (!(e.ctrlKey || e.metaKey)) return;

            const key = e.key.toLowerCase();
            if (key === "z" && !e.shiftKey) {
                e.preventDefault();
                dotNetRef.invokeMethodAsync("OnUndoShortcut");
            } else if (key === "y" || (key === "z" && e.shiftKey)) {
                e.preventDefault();
                dotNetRef.invokeMethodAsync("OnRedoShortcut");
            }
        };
        window.addEventListener("keydown", window._bloodlineUndoHandler);
    },
    unregisterUndoRedo: function () {
        if (window._bloodlineUndoHandler) {
            window.removeEventListener("keydown", window._bloodlineUndoHandler);
            window._bloodlineUndoHandler = null;
        }
    },
    downloadText: function (filename, content, mimeType) {
        const blob = new Blob([content], { type: mimeType || "text/plain;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        URL.revokeObjectURL(url);
    },
    exportSvgAsImage: function (svgString, width, height, mimeType, bgColor, filename) {
        return new Promise((resolve, reject) => {
            const scale = 2;
            const canvas = document.createElement("canvas");
            canvas.width = Math.round(width * scale);
            canvas.height = Math.round(height * scale);
            const ctx = canvas.getContext("2d");

            const svgBlob = new Blob([svgString], { type: "image/svg+xml;charset=utf-8" });
            const url = URL.createObjectURL(svgBlob);
            const img = new Image();
            img.onload = () => {
                if (bgColor) {
                    ctx.fillStyle = bgColor;
                    ctx.fillRect(0, 0, canvas.width, canvas.height);
                }
                ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
                URL.revokeObjectURL(url);
                canvas.toBlob((blob) => {
                    if (!blob) {
                        reject(new Error("Could not render image."));
                        return;
                    }
                    const dlUrl = URL.createObjectURL(blob);
                    const link = document.createElement("a");
                    link.href = dlUrl;
                    link.download = filename;
                    document.body.appendChild(link);
                    link.click();
                    document.body.removeChild(link);
                    URL.revokeObjectURL(dlUrl);
                    resolve();
                }, mimeType, 0.92);
            };
            img.onerror = () => {
                URL.revokeObjectURL(url);
                reject(new Error("Could not render SVG."));
            };
            img.src = url;
        });
    },
    openPrintWindow: function (htmlContent) {
        return new Promise((resolve) => {
            const oldFrame = document.getElementById("bloodline-print-frame");
            if (oldFrame) oldFrame.remove();

            const iframe = document.createElement("iframe");
            iframe.id = "bloodline-print-frame";
            iframe.style.position = "fixed";
            iframe.style.right = "0";
            iframe.style.bottom = "0";
            iframe.style.width = "0";
            iframe.style.height = "0";
            iframe.style.border = "0";
            iframe.setAttribute("aria-hidden", "true");

            const blob = new Blob([htmlContent], { type: "text/html;charset=utf-8" });
            const url = URL.createObjectURL(blob);

            iframe.onload = () => {
                setTimeout(() => {
                    try {
                        iframe.contentWindow.focus();
                        iframe.contentWindow.print();
                    } catch {
                        window.open(url, "_blank");
                    } finally {
                        setTimeout(() => {
                            URL.revokeObjectURL(url);
                            iframe.remove();
                        }, 60000);
                    }
                    resolve(true);
                }, 200);
            };

            iframe.onerror = () => {
                URL.revokeObjectURL(url);
                iframe.remove();
                resolve(false);
            };

            iframe.src = url;
            document.body.appendChild(iframe);
        });
    },
    resizeImage: function (dataUrl, maxSize, quality) {
        return new Promise((resolve, reject) => {
            const img = new Image();
            img.onload = () => {
                const canvas = document.createElement("canvas");
                const side = Math.min(img.width, img.height);
                const sx = (img.width - side) / 2;
                const sy = (img.height - side) / 2;
                const target = Math.min(maxSize, side);

                canvas.width = target;
                canvas.height = target;

                const ctx = canvas.getContext("2d");
                ctx.drawImage(img, sx, sy, side, side, 0, 0, target, target);
                resolve(canvas.toDataURL("image/jpeg", quality));
            };
            img.onerror = () => reject(new Error("Could not read image."));
            img.src = dataUrl;
        });
    },
    resizeFlag: function (dataUrl, maxWidth, quality) {
        return new Promise((resolve, reject) => {
            const img = new Image();
            img.onload = () => {
                const scale = Math.min(1, maxWidth / img.width);
                const width = Math.max(1, Math.round(img.width * scale));
                const height = Math.max(1, Math.round(img.height * scale));

                const canvas = document.createElement("canvas");
                canvas.width = width;
                canvas.height = height;

                const ctx = canvas.getContext("2d");
                ctx.drawImage(img, 0, 0, width, height);
                resolve(canvas.toDataURL("image/png", quality));
            };
            img.onerror = () => reject(new Error("Could not read flag image."));
            img.src = dataUrl;
        });
    }
};
