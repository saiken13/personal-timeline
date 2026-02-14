// src/components/timeline/TimelineEntry.tsx
import React, { useState } from 'react';
import type { TimelineEntry } from '../../types/TimelineEntry';

interface Props {
  entry: TimelineEntry;
  onDelete: () => void;
  onUpdate: (id: number, updates: Partial<TimelineEntry>) => void;
}

const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5104';

/**
 * Treat dates coming from the API as UTC if they have no timezone info.
 *   "2025-11-23T03:01:00Z"      -> new Date(iso)
 *   "2025-11-23T03:01:00+01:00" -> new Date(iso)
 *   "2025-11-23T03:01:00"       -> new Date(iso + "Z")  (assume UTC)
 */
const parseApiDate = (iso: string) => {
  if (!iso) return new Date();

  // has explicit timezone or Z
  if (/[Zz]|[+-]\d{2}:?\d{2}$/.test(iso)) {
    return new Date(iso);
  }

  // no timezone → treat as UTC
  return new Date(iso + 'Z');
};

// helper to convert ISO (UTC) → "YYYY-MM-DDTHH:MM" local string for <input type="datetime-local">
const toLocalInputValue = (iso: string) => {
  const d = parseApiDate(iso);
  const local = new Date(d.getTime() - d.getTimezoneOffset() * 60000);
  return local.toISOString().slice(0, 16);
};

// pretty local display for the card header
const formatEntryDate = (iso: string) => {
  const d = parseApiDate(iso);
  return d.toLocaleString();
};

// Friendly labels for known providers
const providerLabel: Record<string, string> = {
  spotify: 'Spotify',
  github: 'GitHub',
  steam: 'Steam',
  strava: 'Strava',
};

export const TimelineEntryCard: React.FC<Props> = ({
  entry,
  onDelete,
  onUpdate,
}) => {
  // Human label for the source (used in chip + “View on …” button)
  const sourceLabel =
    entry.sourceApi && providerLabel[entry.sourceApi.toLowerCase()]
      ? providerLabel[entry.sourceApi.toLowerCase()]
      : entry.sourceApi
      ? entry.sourceApi.toUpperCase()
      : 'Manual';

  const [isEditing, setIsEditing] = useState(false);
  const [title, setTitle] = useState(entry.title);
  const [description, setDescription] = useState(entry.description ?? '');
  const [category, setCategory] = useState(entry.category);
  const [entryType, setEntryType] = useState(entry.entryType);
  const [eventDate, setEventDate] = useState<string>(() =>
    toLocalInputValue(entry.eventDate),
  );

  // rich content
  const [imageUrl, setImageUrl] = useState(entry.imageUrl ?? '');
  const [externalUrl, setExternalUrl] = useState(entry.externalUrl ?? '');
  const [metadata, setMetadata] = useState(entry.metadata ?? '');

  // upload state
  const [isUploading, setIsUploading] = useState(false);
  const [uploadError, setUploadError] = useState<string | null>(null);

  const startEdit = () => {
    setTitle(entry.title);
    setDescription(entry.description ?? '');
    setCategory(entry.category);
    setEntryType(entry.entryType);
    setEventDate(toLocalInputValue(entry.eventDate));
    setImageUrl(entry.imageUrl ?? '');
    setExternalUrl(entry.externalUrl ?? '');
    setMetadata(entry.metadata ?? '');
    setUploadError(null);
    setIsEditing(true);
  };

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

      const res = await fetch(`${API_BASE_URL}/api/timeline/upload-image`, {
        method: 'POST',
        body: formData,
        credentials: 'include',
      });

      if (!res.ok) {
        throw new Error(`Upload failed (${res.status})`);
      }

      const data: { imageUrl: string } = await res.json();
      setImageUrl(data.imageUrl);
    } catch (err) {
      console.error('Image upload (edit) failed', err);
      setUploadError('Failed to upload image. Please try again.');
    } finally {
      setIsUploading(false);
      e.target.value = '';
    }
  };

  const handleSave = () => {
    if (!title.trim()) return;

    const updatedDate = new Date(eventDate).toISOString(); // store as UTC

    onUpdate(entry.id, {
      title: title.trim(),
      description: description.trim() || null,
      category: category.trim(),
      entryType,
      eventDate: updatedDate,
      imageUrl: imageUrl.trim() || null,
      externalUrl: externalUrl.trim() || null,
      metadata: metadata.trim() || null,
    });

    setIsEditing(false);
  };

  const handleCancel = () => {
    setIsEditing(false);
    setTitle(entry.title);
    setDescription(entry.description ?? '');
    setCategory(entry.category);
    setEntryType(entry.entryType);
    setEventDate(toLocalInputValue(entry.eventDate));
    setImageUrl(entry.imageUrl ?? '');
    setExternalUrl(entry.externalUrl ?? '');
    setMetadata(entry.metadata ?? '');
    setUploadError(null);
  };

  const handleDeleteClick = () => {
    const confirmed = window.confirm(
      `Are you sure you want to delete this ${
        sourceLabel === 'Manual' ? 'entry' : `${sourceLabel} entry`
      }?`,
    );
    if (!confirmed) return;
    onDelete();
  };

  // Pretty-print metadata for non-edit view
  let prettyMetadata: string | null = null;
  if (entry.metadata) {
    try {
      const parsed = JSON.parse(entry.metadata);
      prettyMetadata = JSON.stringify(parsed, null, 2);
    } catch {
      prettyMetadata = entry.metadata;
    }
  }

  return (
    <article className="timeline-entry-card">
      <div className="timeline-entry-main">
        {isEditing ? (
          <>
            <div className="field">
              <label className="field-label">Title</label>
              <input
                className="field-input"
                value={title}
                onChange={(e) => setTitle(e.target.value)}
              />
            </div>

            <div className="field">
              <label className="field-label">Description</label>
              <textarea
                className="field-textarea"
                value={description}
                onChange={(e) => setDescription(e.target.value)}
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
                    setEntryType(e.target.value as TimelineEntry['entryType'])
                  }
                >
                  <option value="Activity">Activity</option>
                  <option value="Achievement">Achievement</option>
                  <option value="Milestone">Milestone</option>
                  <option value="Memory">Memory</option>
                </select>
              </div>
            </div>

            <div className="field">
              <label className="field-label">Category</label>
              <input
                className="field-input"
                value={category}
                onChange={(e) => setCategory(e.target.value)}
              />
            </div>

            <div className="field">
              <label className="field-label">Image URL</label>
              <input
                className="field-input"
                type="url"
                value={imageUrl}
                onChange={(e) => setImageUrl(e.target.value)}
              />
            </div>

            <div className="field">
              <label className="field-label">Upload New Image</label>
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
              <label className="field-label">External Link</label>
              <input
                className="field-input"
                type="url"
                value={externalUrl}
                onChange={(e) => setExternalUrl(e.target.value)}
              />
            </div>

            <div className="field">
              <label className="field-label">Metadata</label>
              <textarea
                className="field-textarea"
                value={metadata}
                onChange={(e) => setMetadata(e.target.value)}
                rows={3}
              />
            </div>

            <div className="timeline-entry-tags">
              {category && (
                <span className="chip chip-category">{category}</span>
              )}
              <span className="chip chip-source">{sourceLabel}</span>
            </div>
          </>
        ) : (
          <>
            <div className="timeline-entry-header">
              <h3 className="timeline-entry-title">{entry.title}</h3>
              <span className="chip chip-type">{entry.entryType}</span>
            </div>

            {entry.description && (
              <p className="timeline-entry-desc">{entry.description}</p>
            )}

            {entry.imageUrl && (
              <div style={{ marginTop: '0.4rem' }}>
                <img
                  src={entry.imageUrl}
                  alt={entry.title}
                  style={{
                    maxWidth: '180px',
                    borderRadius: '0.6rem',
                    border: '1px solid rgba(209, 213, 219, 0.8)',
                  }}
                />
              </div>
            )}

            {/* NEW: nice “View on …” button when we have a source URL */}
            {entry.externalUrl && (
              <p
                style={{
                  marginTop: '0.35rem',
                  fontSize: '0.8rem',
                }}
              >
                <a
                  href={entry.externalUrl}
                  target="_blank"
                  rel="noreferrer"
                  style={{
                    color: '#2563eb',
                    textDecoration: 'underline',
                    fontWeight: 500,
                  }}
                >
                  View on {sourceLabel === 'Manual' ? 'Source' : sourceLabel}
                </a>
              </p>
            )}

            {prettyMetadata && (
              <pre
                style={{
                  marginTop: '0.35rem',
                  fontSize: '0.7rem',
                  background: '#f3f4f6',
                  padding: '0.4rem 0.5rem',
                  borderRadius: '0.5rem',
                  maxHeight: '120px',
                  overflow: 'auto',
                }}
              >
                {prettyMetadata}
              </pre>
            )}

            <div className="timeline-entry-tags">
              {entry.category && (
                <span className="chip chip-category">
                  {entry.category}
                </span>
              )}
              <span className="chip chip-source">{sourceLabel}</span>
            </div>
          </>
        )}
      </div>

      <div className="timeline-entry-meta">
        <span className="timeline-entry-date">
          {formatEntryDate(entry.eventDate)}
        </span>

        <div className="timeline-entry-actions">
          {isEditing ? (
            <>
              <button
                type="button"
                className="chip-button"
                onClick={handleSave}
              >
                Save
              </button>
              <button
                type="button"
                className="chip-button"
                onClick={handleCancel}
              >
                Cancel
              </button>
            </>
          ) : (
            <>
              <button
                type="button"
                className="chip-button"
                onClick={startEdit}
              >
                Edit
              </button>
              <button
                type="button"
                className="chip-button chip-button-danger"
                onClick={handleDeleteClick}
              >
                Delete
              </button>
            </>
          )}
        </div>
      </div>
    </article>
  );
};
