// EnglishPartner 语音桥接：浏览器 Web Speech API（朗读离线，识别需浏览器支持）
globalThis.__epSpeech = {
  speak(text) {
    if (!('speechSynthesis' in window)) return false;
    try {
      speechSynthesis.cancel();
      const u = new SpeechSynthesisUtterance(text);
      u.lang = 'en-US';
      u.rate = 0.85;
      speechSynthesis.speak(u);
      return true;
    } catch (e) { return false; }
  },

  listen() {
    return new Promise((resolve) => {
      const SR = window.SpeechRecognition || window.webkitSpeechRecognition;
      if (!SR) { resolve(null); return; }
      try {
        const r = new SR();
        r.lang = 'en-US';
        r.interimResults = false;
        r.maxAlternatives = 1;
        r.onresult = (e) => resolve(e.results[0][0].transcript);
        r.onerror = () => resolve(null);
        r.onend = () => resolve(null);
        r.start();
      } catch (e) { resolve(null); }
    });
  },

  canSpeak() {
    return 'speechSynthesis' in window;
  },

  canListen() {
    return !!(window.SpeechRecognition || window.webkitSpeechRecognition);
  },
};
