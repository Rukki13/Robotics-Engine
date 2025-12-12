var GetURL = {
    GetURLFromPage: function () {
        var returnStr = window.top.location.href;
        var buffer = _malloc(lengthBytesUTF8(returnStr) + 1);
        stringToUTF8(returnStr, buffer, lengthBytesUTF8(returnStr) + 1);
        return buffer;
    }
};

mergeInto(LibraryManager.library, GetURL);