import React from 'react';
import ReactDOM from 'react-dom/client';
import './index.css';
import { App } from './App';
import { AuthProvider } from './context/AuthContext';
import { TimelineProvider } from './context/TimelineContext';

ReactDOM.createRoot(document.getElementById('root') as HTMLElement).render(
  <React.StrictMode>
    <AuthProvider>
      <TimelineProvider>
        <App />
      </TimelineProvider>
    </AuthProvider>
  </React.StrictMode>,
);
