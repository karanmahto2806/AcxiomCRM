// Custom client-side unobtrusive validator for [NotInPastDate]
if (window.jQuery && window.jQuery.validator && window.jQuery.validator.unobtrusive) {
    window.jQuery.validator.addMethod("notpastdate", function (value) {
        if (!value) return true;

        const statusEl = document.getElementById("Status");
        const stageEl = document.getElementById("Stage");
        const statusVal = statusEl ? statusEl.value : "";
        const stageVal = stageEl ? stageEl.value : "";
        const closedValues = ["Completed", "Missed", "Cancelled", "Won", "Lost"];
        if (closedValues.includes(statusVal) || closedValues.includes(stageVal)) {
            return true;
        }

        const today = new Date();
        today.setHours(0, 0, 0, 0);
        const parts = value.split("-");
        if (parts.length !== 3) return true;
        const selected = new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
        return selected >= today;
    });

    window.jQuery.validator.unobtrusive.adapters.addBool("notpastdate");
}
