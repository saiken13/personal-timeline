// src/components/auth/LoginForm.tsx
import { useAuth } from '../../hooks/useAuth';

export const LoginForm: React.FC = () => {
  const { loginWithProvider } = useAuth();

  return (
    <div className="login-page">
      <div className="login-overlay">
        <div className="login-card">
          <h1 className="login-title">Sign in to Personal Timeline</h1>
          <p className="login-subtitle">
            Connect with your favorite platforms to build your digital story.
          </p>

          <div className="login-buttons">
            <button
              onClick={() => loginWithProvider('google')}
              className="btn btn-google"
            >
              Continue with Google
            </button>
          </div>

          <p className="login-footer">
            © {new Date().getFullYear()} Personal Timeline. Built with React
            &amp; TypeScript.
          </p>
        </div>
      </div>
    </div>
  );
};
