import { useEffect } from 'react';

export const OAuthCallback: React.FC = () => {
  useEffect(() => {
    // later: read query params, call backend to finalize login
    console.log('OAuth callback page mounted (stub)');
  }, []);

  return (
    <div className="flex min-h-[60vh] items-center justify-center">
      <div className="rounded-xl border bg-white px-6 py-4 shadow-sm">
        <p className="text-sm text-gray-700">Processing your login… You can close this tab soon.</p>
      </div>
    </div>
  );
};
