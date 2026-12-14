mergeInto(LibraryManager.library, {
  AtlasConnected: function () {
    return window.atlasHost ? 1 : 0;
  },
  AtlasReadInt: function (key) {
    return window.atlasHost.read(UTF8ToString(key)) | 0;
  },
  AtlasReadString: function (key) {
    var value = String(window.atlasHost.read(UTF8ToString(key)) || "");
    var capacity = lengthBytesUTF8(value) + 1;
    var buffer = _malloc(capacity);
    stringToUTF8(value, buffer, capacity);
    return buffer;
  },
  AtlasWriteInt: function (key, value) {
    window.atlasHost.write(UTF8ToString(key), value);
  },
  AtlasWriteString: function (key, value) {
    window.atlasHost.write(UTF8ToString(key), UTF8ToString(value));
  },
  AtlasReset: function () {
    window.atlasHost.reset();
  },
  AtlasEvent: function (kind, value, detail) {
    window.atlasHost.notify(UTF8ToString(kind), value, detail);
  }
});
