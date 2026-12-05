// The signature pad in the new order window (§3, Create an order, milestone 3): the customer signs on the tablet
// with a finger, a pen or the mouse. NewOrderWindow calls init when the signature step is shown, clear for Clear,
// and toPngBase64 for Sign and create. The bUnit tests answer these calls themselves (NewOrderWindowTests).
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

    // The picture as base64, without "data:image/png;base64,", or null when nothing is drawn.
    toPngBase64(id) {
        const canvas = document.getElementById(id);
        if (!canvas || canvas.dataset.signed !== "yes") {
            return null;
        }
        return canvas.toDataURL("image/png").split(",")[1];
    }
};
