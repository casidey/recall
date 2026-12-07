// Small browser helpers. Blazor runs on the server, so anything that needs the browser lives here.
window.recall = (() => {
  let recallKeys = null;

  // ⌘K / Ctrl+K focuses the search bar on every page.
  document.addEventListener('keydown', (e) => {
    if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === 'k') {
      const box = document.getElementById('cmdk');
      if (box) { e.preventDefault(); box.focus(); }
    }
  });

  const typing = (el) => !!el.closest('textarea, input, select, [contenteditable="true"]');

  return {
    timeZone: () => Intl.DateTimeFormat().resolvedOptions().timeZone,

    blur: (id) => document.getElementById(id)?.blur(),

    // Saves text as a file (used for the JSON backup).
    download: (fileName, text) => {
      const url = URL.createObjectURL(new Blob([text], { type: 'application/json' }));
      const a = Object.assign(document.createElement('a'), { href: url, download: fileName });
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);
    },

    // Recall mode: H, 1–4 and Enter go to the page unless the user is typing.
    attachRecallKeys: (dotnet) => {
      if (recallKeys) document.removeEventListener('keydown', recallKeys);
      recallKeys = (e) => {
        if (e.metaKey || e.ctrlKey || e.altKey || typing(e.target)) return;
        if (['1', '2', '3', '4', 'h', 'H', 'Enter'].includes(e.key)) {
          e.preventDefault();
          dotnet.invokeMethodAsync('OnKey', e.key);
        }
      };
      document.addEventListener('keydown', recallKeys);
    },

    detachRecallKeys: () => {
      if (recallKeys) document.removeEventListener('keydown', recallKeys);
      recallKeys = null;
    },
  };
})();
