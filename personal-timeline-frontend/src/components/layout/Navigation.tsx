// src/components/layout/Navigation.tsx
import React from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';

export const Navigation: React.FC = () => {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  return (
    <header className="navbar">
      <div className="navbar-inner">
        {/* LEFT: logo + main nav links */}
        <div className="navbar-left">
          <button
            type="button"
            className="navbar-logo"
            onClick={() => navigate('/')}
          >
            <span className="navbar-logo-icon" aria-hidden="true">
              🪐
            </span>
            <span className="navbar-logo-text">Personal Timeline</span>
          </button>

          <nav className="navbar-links">
            <NavLink
              to="/"
              end
              className={({ isActive }) =>
                isActive ? 'nav-link nav-link-active' : 'nav-link'
              }
            >
              Dashboard
            </NavLink>
            <NavLink
              to="/timeline"
              className={({ isActive }) =>
                isActive ? 'nav-link nav-link-active' : 'nav-link'
              }
            >
              Timeline
            </NavLink>
            <NavLink
              to="/connections"
              className={({ isActive }) =>
                isActive ? 'nav-link nav-link-active' : 'nav-link'
              }
            >
              Connections
            </NavLink>
            <NavLink
              to="/about"
              className={({ isActive }) =>
                isActive ? 'nav-link nav-link-active' : 'nav-link'
              }
            >
              About
            </NavLink>
            <NavLink
              to="/profile"
              className={({ isActive }) =>
                isActive ? 'nav-link nav-link-active' : 'nav-link'
              }
            >
              Profile
            </NavLink>
          </nav>
        </div>

        {/* RIGHT: user + logout */}
        <div className="navbar-right">
          {user && (
            <>
              <button
                type="button"
                className="navbar-user"
                onClick={() => navigate('/profile')}
              >
                <span className="navbar-user-greeting">Hi,&nbsp;</span>
                <span className="navbar-user-name">
                  {user.displayName || user.email}
                </span>
              </button>
              <button
                type="button"
                className="btn-outline"
                onClick={logout}
              >
                Logout
              </button>
            </>
          )}
        </div>
      </div>
    </header>
  );
};
