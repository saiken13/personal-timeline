// src/components/timeline/EntryForm.tsx
import React, { useState } from 'react';
import { useAuth } from '../../hooks/useAuth';
import type { CreateTimelineEntry } from '../../types/TimelineEntry';

interface EntryFormProps {
  onCreate: (entry: CreateTimelineEntry) => void;
}

const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5104';

// Local date/time for datetime-local: "YYYY-MM-DDTHH:MM"
const now = new Date();
const todayLocal = new Date(now.getTime() - now.getTimezoneOffset() * 60000)
  .toISOString()
  .slice(0, 16);

export const EntryForm: React.FC<EntryFormProps> = ({ onCreate }) => {
  const { user } = useAuth();

  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [eventDate, setEventDate] = useState(todayLocal);
  const [entryType, setEntryType] = useState<
    'Achievement' | 'Activity' | 'Milestone' | 'Memory'
  >('Activity');
  const [category, setCategory] = useState('General');
  const [source, setSource] =
    useState<'manual' | 'spotify' | 'steam' | 'myfitnesspal' | 'github'>(
      'manual'
    );

  // Rich content
  const [imageUrl, setImageUrl] = useState('');
  const [externalUrl, setExternalUrl] = useState('');
  const [metadata, setMetadata] = useState('');

  // Upload state
  const [isUploading, setIsUploading] = useState(false);
  const [uploadError, setUploadError] = useState<string | null>(null);

  const handleImageFileChange = async (
    e: React.ChangeEvent<HTMLInputElement>,
  ) => {
    const file = e.target.files?.[0];
    if (!file) return;

    const formData = new FormData();
    formData.append('file', file);

    try {
      setIsUploading(true);
      setUploadError(null);

      const res = await fetch(
        `${API_BASE_URL}/api/timeline/upload-image`,
        {
          method: 'POST',
          body: formData,
          credentials: 'include',
        },
      );

      if (!res.ok) {
        throw new Error(`Upload failed with status ${res.status}`);
      }

      const data: { imageUrl: string } = await res.json();
      setImageUrl(data.imageUrl);
    } catch (err) {
      console.error('Image upload failed', err);
      setUploadError('Failed to upload image. Please try again.');
    } finally {
      setIsUploading(false);
      // clear file input so same file can be chosen again if needed
      //e.target.value = '';
    }
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!title.trim()) return;

    const payload: CreateTimelineEntry = {
      userId: user?.id ?? 1, // backend ignores this and uses cookie
      title: title.trim(),
      description: description.trim() || null,
      eventDate: new Date(eventDate).toISOString(), // UTC
      entryType,
      category: category.trim() || 'General',
      imageUrl: imageUrl.trim() || null,
      externalUrl: externalUrl.trim() || null,
      sourceApi: source === 'manual' ? null : source,
      externalId: null,
      metadata: metadata.trim() || null,
    };

    onCreate(payload);

    // reset form
    setTitle('');
    setDescription('');
    setEventDate(todayLocal);
    setEntryType('Activity');
    setCategory('General');
    setSource('manual');
    setImageUrl('');
    setExternalUrl('');
    setMetadata('');
    setUploadError(null);
  };

  return (
    <form className="entry-form" onSubmit={handleSubmit}>
      <div className="field">
        <label className="field-label">Title</label>
        <input
          className="field-input"
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder="Finished a big project..."
        />
      </div>

      <div className="field">
        <label className="field-label">Description</label>
        <textarea
          className="field-textarea"
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          placeholder="Short note about what happened"
        />
      </div>

      <div className="field-grid">
        <div className="field">
          <label className="field-label">Date &amp; Time</label>
          <input
            type="datetime-local"
            className="field-input"
            value={eventDate}
            onChange={(e) => setEventDate(e.target.value)}
          />
        </div>

        <div className="field">
          <label className="field-label">Type</label>
          <select
            className="field-input"
            value={entryType}
            onChange={(e) =>
              setEntryType(e.target.value as typeof entryType)
            }
          >
            <option value="Activity">Activity</option>
            <option value="Achievement">Achievement</option>
            <option value="Milestone">Milestone</option>
            <option value="Memory">Memory</option>
          </select>
        </div>
      </div>

      <div className="field-grid">
        <div className="field">
          <label className="field-label">Category</label>
          <input
            className="field-input"
            value={category}
            onChange={(e) => setCategory(e.target.value)}
            placeholder="Work, Health, Learning..."
          />
        </div>

        <div className="field">
          <label className="field-label">Source</label>
          <select
            className="field-input"
            value={source}
            onChange={(e) =>
              setSource(
                e.target.value as
                  | 'manual'
                  | 'spotify'
                  | 'steam'
                  | 'myfitnesspal'
                  | 'github',
              )
            }
          >
            <option value="manual">Manual</option>
            <option value="spotify">Spotify</option>
            <option value="steam">Steam</option>
            <option value="myfitnesspal">MyFitnessPal</option>
            <option value="github">GitHub</option>
          </select>
        </div>
      </div>

      {/* Upload button + image URL + metadata */}
      <div className="field">
        <label className="field-label">Image</label>
        <input
          type="file"
          accept="image/*"
          onChange={handleImageFileChange}
        />
        {isUploading && (
          <p className="empty-text">Uploading image…</p>
        )}
        {uploadError && (
          <p className="empty-text" style={{ color: '#b91c1c' }}>
            {uploadError}
          </p>
        )}
      </div>

      <div className="field">
        <label className="field-label">Image URL (optional)</label>
        <input
          type="url"
          className="field-input"
          value={imageUrl}
          onChange={(e) => setImageUrl(e.target.value)}
          placeholder="https://example.com/image.jpg"
        />
      </div>

      <div className="field">
        <label className="field-label">External Link</label>
        <input
          type="url"
          className="field-input"
          value={externalUrl}
          onChange={(e) => setExternalUrl(e.target.value)}
          placeholder="https://example.com/details"
        />
      </div>

      <div className="field">
        <label className="field-label">Metadata (optional)</label>
        <textarea
          className="field-textarea"
          value={metadata}
          onChange={(e) => setMetadata(e.target.value)}
          placeholder={`JSON or notes, e.g.\n{"mood":"happy","tags":["work","cs"]}`}
        />
      </div>

      <button type="submit" className="btn btn-github">
        Add Entry
      </button>
    </form>
  );
};
