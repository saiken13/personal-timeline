import { useState } from 'react';
import type { ApiProvider } from '../types/ApiConnection';

export const useApiSync = () => {
  const [isSyncing, setIsSyncing] = useState(false);
  const [lastSyncedProvider, setLastSyncedProvider] = useState<ApiProvider | null>(null);
  const [error, setError] = useState<string | null>(null);

  const syncProvider = async (provider: ApiProvider) => {
    setIsSyncing(true);
    setError(null);
    setLastSyncedProvider(null);

    try {
      console.log(`Syncing data for ${provider} (stub)`);
      // TODO: call backend /api/integrations/{provider}/sync
      await new Promise((resolve) => setTimeout(resolve, 800));
      setLastSyncedProvider(provider);
    } catch (err) {
      console.error('Error during sync', err);
      setError('Failed to sync. Please try again.');
    } finally {
      setIsSyncing(false);
    }
  };

  return { isSyncing, lastSyncedProvider, error, syncProvider };
};
