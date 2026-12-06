mergeInto(LibraryManager.library, {
  ReadBrowserProgress__deps: ['$UTF8ToString', '$stringToNewUTF8'],
  ReadBrowserProgress: function (key) {
    try {
      var value = localStorage.getItem('kairui-he.shifter.5493201.' + UTF8ToString(key));
      return value === null ? 0 : stringToNewUTF8(value);
    } catch (error) {
      return 0;
    }
  },
  WriteBrowserProgress__deps: ['$UTF8ToString'],
  WriteBrowserProgress: function (key, value) {
    try {
      localStorage.setItem('kairui-he.shifter.5493201.' + UTF8ToString(key), UTF8ToString(value));
    } catch (error) {
      // Unity's ordinary per-build PlayerPrefs remain available when browser storage is restricted.
    }
  }
});
