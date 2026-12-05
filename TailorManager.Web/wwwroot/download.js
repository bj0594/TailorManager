// Saves a text as a file in the browser, like the export of a customer's data (milestone 3, CustomerPrivacy.razor).
window.saveTextFile = (fileName, text) => {
    const link = document.createElement("a");
    link.href = URL.createObjectURL(new Blob([text], { type: "application/json" }));
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(link.href);
};
