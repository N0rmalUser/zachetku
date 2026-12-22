mergeInto(LibraryManager.library, {
  ZachetkuFullscreen: function () {
    var doc = document, page = doc.documentElement;
    if (doc.fullscreenElement || doc.webkitFullscreenElement) { (doc.exitFullscreen || doc.webkitExitFullscreen).call(doc); return; }
    var ask = page.requestFullscreen || page.webkitRequestFullscreen;
    if (!ask) return;
    var wait = ask.call(page);
    if (wait && wait.catch) wait.catch(function () { });
  }
});
