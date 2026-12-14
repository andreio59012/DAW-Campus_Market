$(document).ready(function () {
    $('.summernote').summernote({
        height: 300, 
        placeholder: 'Descrierea produsului…',
        tabsize: 2,
        minHeight: 200,
        focus: true,
        callbacks: {
            onchange: function (contents) {
                var $textarea = $(this)
                $textarea.val($textarea.summernote('isEmpty') ? '' : contents);
                if ($textarea.closest('form').data('validator')) $textarea.valid();
            }
        }
    });

    $('form').each(function () {
        var validator = $(this).data('validator');
        if (validator) validator.settings.ignore = ':hidden:not(.summernote)';
    });
});