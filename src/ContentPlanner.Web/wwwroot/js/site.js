// Small progressive enhancements. Every page still works with JavaScript turned off.
(() => {
  // Filters: submit the form as soon as a dropdown changes.
  document.querySelectorAll('select[data-autosubmit]').forEach((select) =>
    select.addEventListener('change', () => select.form.submit()));

  // Ask before destructive actions (delete, new review link).
  document.querySelectorAll('form[data-confirm]').forEach((form) =>
    form.addEventListener('submit', (e) => {
      if (!window.confirm(form.dataset.confirm)) e.preventDefault();
    }));

  // Copy-to-clipboard buttons for review links.
  document.querySelectorAll('[data-copy]').forEach((btn) =>
    btn.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(btn.dataset.copy);
        btn.textContent = 'Copied';
      } catch {
        btn.previousElementSibling?.select?.();
        btn.textContent = 'Press Ctrl+C';
      }
      setTimeout(() => (btn.textContent = 'Copy'), 2000);
    }));

  // Live character counter on the post form. The limit depends on the platform and
  // counts caption + blank line + hashtags, matching the server-side check.
  const caption = document.getElementById('Caption');
  const tags = document.getElementById('Hashtags');
  const platform = document.getElementById('Platform');
  const counter = document.getElementById('counter');
  if (caption && platform && counter) {
    const limits = JSON.parse(platform.dataset.limits || '{}');
    const update = () => {
      const t = tags?.value.trim() ?? '';
      const length = caption.value.length + (t ? t.length + 2 : 0);
      const limit = limits[platform.value] ?? 2200;
      const left = limit - length;
      counter.textContent = left >= 0
        ? `${length.toLocaleString('en-ZA')} / ${limit.toLocaleString('en-ZA')} characters on ${platform.value}`
        : `${(-left).toLocaleString('en-ZA')} characters over the ${platform.value} limit`;
      counter.classList.toggle('is-over', left < 0);
      counter.classList.toggle('is-near', left >= 0 && left < limit * 0.1);
    };
    [caption, tags, platform].forEach((el) => el?.addEventListener('input', update));
    update();
  }
})();
