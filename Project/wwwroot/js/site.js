document.querySelectorAll('.star-rating:not(.readonly) label').forEach(star => {
    star.addEventListener('click', function () {
        this.style.transform = 'scale(1.2)';
        setTimeout(() => {
            this.style.transform = 'scale(1)';
        }, 200);
    });
});


document.querySelectorAll('.btn-reset-rating').forEach(btn => {
    btn.addEventListener('click', () => {
        const checked = btn.closest('.rating-wrapper')?.querySelector('input[name="Rating"]:checked');
        if (checked) checked.checked = false;
    });
});

document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("#toastContainer .toast").forEach(el => {
        bootstrap.Toast.getOrCreateInstance(el).show();
    });
});