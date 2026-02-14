// src/components/layout/Header.tsx
import React, { type ReactNode } from 'react';

interface HeaderProps {
  title: string;
  subtitle?: string;
  icon?: ReactNode;
}

export const Header: React.FC<HeaderProps> = ({ title, subtitle, icon }) => {
  return (
    <div className="page-header">
      <div className="page-header-main">
        {icon && <div className="page-header-icon">{icon}</div>}
        <div>
          <h1 className="page-header-title">{title}</h1>
          {subtitle && (
            <p className="page-header-subtitle">{subtitle}</p>
          )}
        </div>
      </div>
    </div>
  );
};
