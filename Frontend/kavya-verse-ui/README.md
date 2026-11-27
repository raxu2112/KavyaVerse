# KavyaVerse Frontend (`kavya-verse-ui`)

Single-page web client for **KavyaVerse**, built with **React 19**, **Vite 6**, **React Router 7**, **Axios**, **Lucide Icons**, and **Tailwind CSS v4**.

## Configuration

See [`.env.example`](./.env.example):

```env
VITE_API_BASE_URL=/api
```

During local development, [`vite.config.js`](./vite.config.js) runs on port `5173` and proxies `/api` requests to the ASP.NET Core backend at `http://localhost:5263`, preserving `HttpOnly` refresh cookies cleanly on the same origin.

## Scripts

```powershell
# Start local development server on http://localhost:5173
npm run dev

# Build optimized production bundle into dist/
npm run build

# Preview production bundle locally
npm run preview
```

## Key Features Implemented

- **Raja-Maharaja Aged Scroll Theme**: Sandstone parchment palette (`#EAD8B5`, `#F7ECCE`, `#FBF4DF`), imperial crimson (`#7C1B1B`), dark walnut ink (`#2A180B`), `Cinzel` / `Cormorant Garamond` / `Lora` / Noto Devanagari & Gujarati typography, and Light/Dark/System themes (`src/context/ThemeContext.jsx`).
- **Handmade Rolled Scroll View (`src/components/poems/HandmadeScrollSheet.jsx`)**: Custom SVG deckled-edge cotton parchment with wooden dowels and woven crimson heart emblem used across `/shayari`, Shayari cards (`ShayariSheetCard.jsx`), `HomePage.jsx`, `FavoritesPage.jsx`, and `PoemDetailsPage.jsx` (`Scroll Page` / `Classic Broadsheet` toggle).
- **Morpankh Quill Input (`src/components/auth/WriterPenInput.jsx`)**: Cursor-synced peacock-feather quill writing indicator inside login and registration inputs.
- **Role-Based Dashboards & Code Splitting**: Lazy-loaded routes (`src/routes/AppRoutes.jsx`) for public exploration, authenticated Writer Dashboard (`/dashboard/*`), and Admin Sabha (`/admin/*` including `/admin/write`).
