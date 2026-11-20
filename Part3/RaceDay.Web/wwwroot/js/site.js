// Small progressive enhancements. Every page still works without JavaScript.
(function () {
  // Ask before destructive actions: <button data-confirm="Delete this event?">
  document.addEventListener('click', function (e) {
    var el = e.target.closest('[data-confirm]');
    if (el && !window.confirm(el.getAttribute('data-confirm'))) e.preventDefault();
  });

  // Prevent double submits and show progress on slow actions such as image uploads.
  document.querySelectorAll('form').forEach(function (form) {
    form.addEventListener('submit', function () {
      if (!form.checkValidity || !form.checkValidity()) return;
      if (window.jQuery && window.jQuery.validator && !window.jQuery(form).valid()) return;
      form.querySelectorAll('button[type=submit][data-busy]').forEach(function (b) {
        b.disabled = true;
        b.textContent = b.getAttribute('data-busy');
      });
    });
  });

  // Image inputs: stop obviously wrong files before they are uploaded.
  document.querySelectorAll('input[type=file][data-image]').forEach(function (input) {
    input.addEventListener('change', function () {
      var msg = input.parentElement.querySelector('[data-file-error]');
      var file = input.files[0];
      var problem = '';
      if (file) {
        if (!/\.(jpe?g|png|webp)$/i.test(file.name)) problem = 'Choose a JPG, PNG or WEBP image.';
        else if (file.size > 5 * 1024 * 1024) problem = 'The image must be 5 MB or smaller.';
      }
      if (msg) msg.textContent = problem;
      if (problem) input.value = '';
    });
  });
})();
