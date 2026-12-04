// Вибрация телефона из WebGL (navigator.vibrate); в браузерах без поддержки — ничего.
mergeInto(LibraryManager.library, {
  FF_Vibrate: function (milliseconds) {
    try {
      if (navigator.vibrate) navigator.vibrate(milliseconds);
    } catch (e) {}
  }
});
