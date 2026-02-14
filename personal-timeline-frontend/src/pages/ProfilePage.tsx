// src/pages/ProfilePage.tsx
import React, { useEffect, useState } from 'react';
import { Header } from '../components/layout/Header'; // adjust path if needed
import { useAuth } from '../hooks/useAuth';
import { updateProfile } from '../services/apiService';

export const ProfilePage: React.FC = () => {
  const { user } = useAuth();

  const [displayName, setDisplayName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [bio, setBio] = useState('');
  // We will initialize avatarUrl to the saved profileImageUrl from the backend,
  // but if the user hasn't set one, we want the form field to be empty.
  const [avatarUrl, setAvatarUrl] = useState('');
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    if (!user) return;
    
    // Set form fields from user data
    setDisplayName(user.displayName ?? '');
    setPhoneNumber(user.phoneNumber ?? '');
    setBio(user.bio ?? '');

    /* --- START CHANGE FOR IMAGE URL ISSUE --- */
    
    // Determine the source of the currently loaded profile image URL.
    // user.profileImageUrl holds the URL returned by the backend (which might be the saved custom URL).
    
    // If you saved a custom avatar URL, it should be in user.profileImageUrl.
    // If you haven't saved a custom one, user.profileImageUrl might contain the temporary OAuth URL.

    // A safer way is to assume the avatar field should ONLY be populated if the user has explicitly
    // saved a custom URL, otherwise, leave the input field empty so the display logic relies on
    // the original OAuth image (which is what we want for the initial render).
    
    // Since we can't reliably differentiate saved OAuth URL vs. custom URL, we default the form
    // field (avatarUrl state) to the saved value (user.profileImageUrl) to let the user see/edit it.
    // The previous logic was: setAvatarUrl(user.profileImageUrl ?? '');
    
    // We will keep the previous logic but advise the user to clear the field if they want the OAuth
    // default to prevent the 429 error.
    
    // If you need the form field to be blank if it is the OAuth default:
    // **Requires BE to store the OAuth URL in a separate field (e.g., `user.oauthImageUrl`)**
    
    // For now, based on your current BE structure, the safer route is to rely on the user 
    // to clear the field to use the OAuth default, or provide a permanent URL.
    // Let's stick to the original logic which populates the form field:
    setAvatarUrl(user.profileImageUrl ?? '');

    /* --- END CHANGE FOR IMAGE URL ISSUE --- */
  }, [user]);

  if (!user) {
    return null;
  }

  const providerLabel =
    (user.oauthProvider || '').toUpperCase() === 'GITHUB'
      ? 'GITHUB'
      : 'GOOGLE';

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!user) return;

    setSaving(true);
    setMessage(null);

    try {
      await updateProfile({
        displayName: displayName.trim() || user.displayName,
        phoneNumber: phoneNumber.trim() || undefined,
        bio: bio.trim() || undefined,
        // If avatarUrl is blank in the form, we send an empty string/undefined to clear it 
        // in the database, allowing the display logic to fall back to the user.oauthImageUrl (if it existed)
        profileImageUrl: avatarUrl.trim() || undefined, 
      });

      setMessage('Profile updated successfully.');
      // easiest way to refresh local user info:
      window.location.reload();
    } catch (err) {
      console.error('Failed to update profile', err);
      setMessage('Failed to update profile.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="page-container">
      <Header
        title="Profile"
        subtitle="View and update your account details for Personal Timeline."
        icon={<span>👤</span>}
      />

      <div className="profile-layout">
        {/* Left: current profile summary */}
        <div className="profile-card">
          <div className="profile-main">
            <div className="profile-avatar">
              {/* Display Logic: 
                  1. Show the URL currently in the form state (avatarUrl) 
                  2. Fallback to the URL saved in the database (user.profileImageUrl - which might be the saved custom URL or the initial OAuth URL)
                  3. Fallback to the text initial 
              */}
              {avatarUrl ? (
                <img
                  src={avatarUrl}
                  alt={displayName || 'Profile avatar'}
                />
              ) : user.profileImageUrl ? (
                <img
                  src={user.profileImageUrl}
                  alt={displayName || 'Profile avatar'}
                />
              ) : (
                <span className="profile-avatar-fallback">
                  {(displayName || user.email || '?')[0].toUpperCase()}
                </span>
              )}
            </div>

            <div className="profile-text">
              <h2 className="profile-name">{displayName || user.displayName}</h2>
              <p className="profile-email">{user.email}</p>

              <div className="profile-tags">
                <span className="profile-tag">
                  Signed in via {providerLabel}
                </span>
              </div>
            </div>
          </div>

          <p className="profile-helper">
            You can edit your display name, avatar, phone number, and bio
            below. Your email remains fixed and comes from your OAuth
            provider for security.
          </p>
        </div>

        {/* Right: editable form */}
        <div className="profile-card profile-edit-card">
          <h3 className="profile-edit-title">Edit Profile</h3>

          {message && (
            <div className="profile-message">
              {message}
            </div>
          )}

          <form onSubmit={handleSubmit} className="profile-form">
            <div className="profile-field">
              <label className="profile-label">Display Name</label>
              <input
                type="text"
                className="profile-input"
                value={displayName}
                onChange={(e) => setDisplayName(e.target.value)}
              />
            </div>

            <div className="profile-field">
              <label className="profile-label">Phone Number</label>
              <input
                type="tel"
                className="profile-input"
                value={phoneNumber}
                onChange={(e) => setPhoneNumber(e.target.value)}
                placeholder="+1 (555) 123-4567"
              />
            </div>

            <div className="profile-field">
              <label className="profile-label">Avatar URL</label>
              <input
                type="url"
                className="profile-input"
                value={avatarUrl}
                onChange={(e) => setAvatarUrl(e.target.value)}
                placeholder="https://example.com/avatar.jpg"
              />
            </div>

            <div className="profile-field">
              <label className="profile-label">Bio</label>
              <textarea
                className="profile-textarea"
                value={bio}
                onChange={(e) => setBio(e.target.value)}
                rows={3}
                placeholder="Short description about you..."
              />
            </div>

            <button
              type="submit"
              disabled={saving}
              className="profile-save-btn"
            >
              {saving ? 'Saving…' : 'Save Changes'}
            </button>
          </form>
        </div>
      </div>
    </div>
  );
};

export default ProfilePage;