// src/components/settings/UserProfile.tsx
import { useAuth } from '../../hooks/useAuth';
import { Header } from '../layout/Header';

export const UserProfile: React.FC = () => {
  const { user } = useAuth();

  if (!user) {
    return (
      <div className="page-container">
        <p className="text-sm text-gray-600">
          You need to sign in to view your profile.
        </p>
      </div>
    );
  }

  return (
    <div className="page-container">
      <Header
        title="Profile"
        subtitle="Manage your personal timeline profile."
        icon={<span>👤</span>}
      />
      <div className="rounded-xl border bg-white p-4 shadow-sm">
        <p className="text-sm">
          <span className="font-medium">Name:</span> {user.displayName}
        </p>
        <p className="text-sm">
          <span className="font-medium">Email:</span> {user.email}
        </p>
        <p className="text-sm">
          <span className="font-medium">Provider:</span>{' '}
          {user.oauthProvider ?? 'unknown'}
        </p>
      </div>
    </div>
  );
};
