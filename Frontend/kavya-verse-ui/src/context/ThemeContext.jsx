import { createContext, useContext, useEffect, useState } from 'react';

const ThemeContext = createContext(null);

export function ThemeProvider({ children }) {
  const [darkMode, setDarkMode] = useState(() => {
    const saved = localStorage.getItem('kavyaverse_theme');
    if (saved === 'dark') return true;
    if (saved === 'light') return false;
    return window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false;
  });

  useEffect(() => {
    document.documentElement.classList.toggle('dark', darkMode);
  }, [darkMode]);

  const toggleTheme = () => {
    setDarkMode((prev) => {
      const next = !prev;
      localStorage.setItem('kavyaverse_theme', next ? 'dark' : 'light');
      return next;
    });
  };

  const applyThemePreference = (preference) => {
    if (preference === 'Dark') {
      localStorage.setItem('kavyaverse_theme', 'dark');
      setDarkMode(true);
    } else if (preference === 'Light') {
      localStorage.setItem('kavyaverse_theme', 'light');
      setDarkMode(false);
    } else if (preference === 'System') {
      localStorage.removeItem('kavyaverse_theme');
      setDarkMode(window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false);
    }
  };

  return (
    <ThemeContext.Provider value={{ darkMode, toggleTheme, applyThemePreference }}>
      {children}
    </ThemeContext.Provider>
  );
}

export const useTheme = () => {
  const ctx = useContext(ThemeContext);
  if (!ctx) throw new Error('useTheme must be used within ThemeProvider');
  return ctx;
};
