// Sætter temaet, før siden tegnes, så den ikke blinker. Indlæses i <head> uden defer.
try {
  const theme = localStorage.getItem('ramskov-theme');
  if (theme === 'light' || theme === 'dark') document.documentElement.dataset.theme = theme;
} catch { /* Uden adgang til browserens lager bruges systemets tema. */ }
