let html5QrCode;

window.qrScanner = {
    startScanning: function (dotNetHelper) {
        const config = { fps: 15, qrbox: { width: 250, height: 250 } };

        // Element prüfen
        const element = document.getElementById("reader");
        if (!element) return;

        if (!html5QrCode) {
            html5QrCode = new Html5Qrcode("reader");
        }

        html5QrCode.start(
            { facingMode: "environment" },
            config,
            (decodedText) => {
                // Den Wert SOFORT an C# senden
                dotNetHelper.invokeMethodAsync('OnResultFound', decodedText);

                // Scanner stoppen, aber Fehler abfangen (falls schon gestoppt)
                html5QrCode.stop().catch(err => console.warn("Scanner konnte nicht gestoppt werden:", err));
            },
            () => { /* Ignoriere Scan-Fehler (Suchen...) */ }
        ).catch((err) => {
            console.error("Kamera-Fehler:", err);
        });
    },
    stopScanning: async function () {
        if (html5QrCode && html5QrCode.isScanning) {
            try {
                await html5QrCode.stop();
            } catch (err) {
                console.warn("Manueller Stop fehlgeschlagen:", err);
            }
        }
    },
    scanImage: async function (dotNetHelper, inputFileId) {
        const fileInput = document.getElementById(inputFileId);
        if (!fileInput || fileInput.files.length === 0) return;

        const imageFile = fileInput.files[0];
        if (!html5QrCode) {
            html5QrCode = new Html5Qrcode("reader-hidden", true);
        }

        try {
            // Hinweiß: html5-qrcode scanImage scannt das ganze Bild. 
            // Manche Browser/Umgebungen unterstützen noch keine Multi-Erkennung nativ, 
            // aber wir versuchen den besten Treffer zu landen.
            const decodedText = await html5QrCode.scanFileV2(imageFile, true);
            
            // Wir senden das Ergebnis als Liste (auch wenn es nur eins ist), 
            // um für zukünftige echte Multi-Scanner bereit zu sein.
            dotNetHelper.invokeMethodAsync('OnMultipleResultsFound', [decodedText.decodedText]);
        } catch (err) {
            console.error("Bild-Scan Fehler:", err);
            dotNetHelper.invokeMethodAsync('OnMultipleResultsFound', []);
        }
    }
};
