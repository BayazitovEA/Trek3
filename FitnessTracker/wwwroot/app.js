window.fitness = {
    openDialog(dialog) {
        dialog.showModal();
        dialog.addEventListener("click", event => {
            if (event.target !== dialog) return;
            const rect = dialog.getBoundingClientRect();
            if (event.clientX < rect.left || event.clientX > rect.right ||
                event.clientY < rect.top || event.clientY > rect.bottom) dialog.close();
        });
    },
    profile() {
        try { return Number(localStorage.getItem("pulse.profile")) || 0; }
        catch { return 0; }
    },
    remember(id) {
        try { localStorage.setItem("pulse.profile", id); }
        catch { /* Профиль остаётся доступен до закрытия страницы. */ }
    }
};
