// The signature pad in the new order window (§3, Create an order, milestone 3): the customer signs on the tablet
// with a finger, a pen or the mouse. NewOrderWindow calls init when the signature step is shown, clear for Clear,
// drawTestSignature for Use a test signature, and toPngBase64 for Sign and create. The bUnit tests answer these calls themselves (NewOrderWindowTests).
window.signaturePad = {
    init(id) {
        const canvas = document.getElementById(id);
        if (!canvas) {
            return;
        }
        const context = canvas.getContext("2d");
        context.lineWidth = 2.5;
        context.lineCap = "round";
        context.strokeStyle = "#1a1a1a";
        canvas.dataset.signed = "";
        canvas.style.touchAction = "none";

        // The canvas can be shown smaller than its size, so the point is scaled to the canvas.
        const point = (e) => {
            const box = canvas.getBoundingClientRect();
            return [(e.clientX - box.left) * canvas.width / box.width, (e.clientY - box.top) * canvas.height / box.height];
        };
        let drawing = false;
        canvas.onpointerdown = (e) => {
            drawing = true;
            canvas.setPointerCapture(e.pointerId);
            context.beginPath();
            context.moveTo(...point(e));
        };
        canvas.onpointermove = (e) => {
            if (!drawing) {
                return;
            }
            context.lineTo(...point(e));
            context.stroke();
            canvas.dataset.signed = "yes";
        };
        canvas.onpointerup = () => drawing = false;
        canvas.onpointercancel = () => drawing = false;
    },

    clear(id) {
        const canvas = document.getElementById(id);
        if (!canvas) {
            return;
        }
        canvas.getContext("2d").clearRect(0, 0, canvas.width, canvas.height);
        canvas.dataset.signed = "";
    },

    // A made-up signature, for the "Use a test signature" button (TestSignature): a few curves like a name written fast,
    // and a line under it. It counts as signed, so Sign and create sends it like a drawn one.
    drawTestSignature(id) {
        const canvas = document.getElementById(id);
        if (!canvas) {
            return;
        }
        const context = canvas.getContext("2d");
        const w = canvas.width;
        const h = canvas.height;
        context.clearRect(0, 0, w, h);
        context.lineWidth = 2.5;
        context.lineCap = "round";
        context.lineJoin = "round";
        context.strokeStyle = "#1a1a1a";
        context.beginPath();
        context.moveTo(w * 0.12, h * 0.62);
        context.bezierCurveTo(w * 0.16, h * 0.15, w * 0.25, h * 0.15, w * 0.22, h * 0.7);
        context.bezierCurveTo(w * 0.21, h * 0.85, w * 0.3, h * 0.38, w * 0.36, h * 0.55);
        context.bezierCurveTo(w * 0.42, h * 0.72, w * 0.46, h * 0.32, w * 0.52, h * 0.5);
        context.bezierCurveTo(w * 0.58, h * 0.66, w * 0.63, h * 0.28, w * 0.7, h * 0.48);
        context.bezierCurveTo(w * 0.76, h * 0.62, w * 0.82, h * 0.5, w * 0.88, h * 0.4);
        context.stroke();
        context.beginPath();
        context.moveTo(w * 0.1, h * 0.8);
        context.quadraticCurveTo(w * 0.5, h * 0.9, w * 0.9, h * 0.74);
        context.stroke();
        canvas.dataset.signed = "yes";
    },

    // The picture as base64, without "data:image/png;base64,", or null when nothing is drawn.
    toPngBase64(id) {
        const canvas = document.getElementById(id);
        if (!canvas || canvas.dataset.signed !== "yes") {
            return null;
        }
        return canvas.toDataURL("image/png").split(",")[1];
    }
};
