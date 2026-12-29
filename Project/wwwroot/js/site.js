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

document.addEventListener("DOMContentLoaded", () => {
    const countdowns = document.querySelectorAll(".reservation-countdown");
    if (countdowns.length === 0) return;

    const interval = setInterval(() => {
        let anyExpired = false;

        countdowns.forEach(e => {
            let seconds = parseInt(e.dataset.remainingSeconds, 10);
            if (isNaN(seconds) || seconds <= 0) return;

            seconds--;
            e.dataset.remainingSeconds = seconds;

            if (seconds <= 0) {
                const btn = document.querySelector(`.cancel-btn-${e.dataset.reservationId}`);
                if (btn) btn.disabled = true;
                anyExpired = true;
            } else {
                e.innerHTML = `Mai poți anula în: <strong>${seconds}s</strong>`
            }
        });

        if (anyExpired) {
            clearInterval(interval);
            setTimeout(() => location.reload(), 1000);
        }
    }, 1000);
});