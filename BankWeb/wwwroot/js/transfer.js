// transfer.js
// Purpose:
//  - Prevent double submit by disabling the button and showing a spinner
//  - Let server-side toasts display after the response (TempData-based)
//
// Data structures:
//  - Simple DOM toggling; no state persisted.

(function () {
    const form = document.getElementById('transfer-form');
    if (!form) return;

    const submitBtn = document.getElementById('submit-btn');
    const spinner = document.getElementById('submit-spinner');

    form.addEventListener('submit', function () {
        if (submitBtn) submitBtn.setAttribute('disabled', 'disabled');
        if (spinner) spinner.classList.remove('d-none');
    });
})();
