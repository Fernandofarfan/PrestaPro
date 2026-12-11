// IndexedDB Utility for PrestaPro Offline Collections and Caching

const DB_NAME = 'prestapro_offline_db';
const DB_VERSION = 1;

export interface OfflineCollectionRecord {
  id: string;
  idCuota: number;
  idPrestamo: number;
  dni: number;
  nombre: string;
  monto: number;
  medioPago: number;
  observaciones?: string;
  gpsCoords?: string;
  timestamp: string;
  synced: boolean;
}

export function openDatabase(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    if (!('indexedDB' in window)) {
      reject(new Error('IndexedDB no está soportado en este navegador'));
      return;
    }

    const request = indexedDB.open(DB_NAME, DB_VERSION);

    request.onupgradeneeded = (event: IDBVersionChangeEvent) => {
      const db = (event.target as IDBOpenDBRequest).result;
      if (!db.objectStoreNames.contains('collections_queue')) {
        db.createObjectStore('collections_queue', { keyPath: 'id' });
      }
      if (!db.objectStoreNames.contains('cached_routes')) {
        db.createObjectStore('cached_routes', { keyPath: 'key' });
      }
    };

    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

export async function saveOfflineCollection(item: Omit<OfflineCollectionRecord, 'id' | 'timestamp' | 'synced'>): Promise<OfflineCollectionRecord> {
  const record: OfflineCollectionRecord = {
    ...item,
    id: `OFFLINE-${Date.now()}-${Math.random().toString(36).substr(2, 9)}`,
    timestamp: new Date().toISOString(),
    synced: false,
  };

  try {
    const db = await openDatabase();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('collections_queue', 'readwrite');
      const store = tx.objectStore('collections_queue');
      const req = store.put(record);
      req.onsuccess = () => resolve(record);
      req.onerror = () => reject(req.error);
    });
  } catch {
    // Fallback a localStorage si IndexedDB falla
    const existing = JSON.parse(localStorage.getItem('presta_offline_collections') || '[]');
    existing.push(record);
    localStorage.setItem('presta_offline_collections', JSON.stringify(existing));
    return record;
  }
}

export async function getOfflineCollections(): Promise<OfflineCollectionRecord[]> {
  try {
    const db = await openDatabase();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('collections_queue', 'readonly');
      const store = tx.objectStore('collections_queue');
      const req = store.getAll();
      req.onsuccess = () => resolve(req.result || []);
      req.onerror = () => reject(req.error);
    });
  } catch {
    // Fallback a localStorage
    return JSON.parse(localStorage.getItem('presta_offline_collections') || '[]');
  }
}

export async function deleteOfflineCollection(id: string): Promise<void> {
  try {
    const db = await openDatabase();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('collections_queue', 'readwrite');
      const store = tx.objectStore('collections_queue');
      const req = store.delete(id);
      req.onsuccess = () => resolve();
      req.onerror = () => reject(req.error);
    });
  } catch {
    const existing: OfflineCollectionRecord[] = JSON.parse(localStorage.getItem('presta_offline_collections') || '[]');
    const filtered = existing.filter(item => item.id !== id);
    localStorage.setItem('presta_offline_collections', JSON.stringify(filtered));
  }
}

export async function clearOfflineCollections(): Promise<void> {
  try {
    const db = await openDatabase();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('collections_queue', 'readwrite');
      const store = tx.objectStore('collections_queue');
      const req = store.clear();
      req.onsuccess = () => resolve();
      req.onerror = () => reject(req.error);
    });
  } catch {
    localStorage.removeItem('presta_offline_collections');
  }
}

export async function cacheRouteData(key: string, data: unknown): Promise<void> {
  try {
    const db = await openDatabase();
    const tx = db.transaction('cached_routes', 'readwrite');
    const store = tx.objectStore('cached_routes');
    store.put({ key, data, cachedAt: new Date().toISOString() });
  } catch {
    localStorage.setItem(`presta_cache_${key}`, JSON.stringify(data));
  }
}

export async function getCachedRouteData<T = unknown>(key: string): Promise<T | null> {
  try {
    const db = await openDatabase();
    return new Promise((resolve) => {
      const tx = db.transaction('cached_routes', 'readonly');
      const store = tx.objectStore('cached_routes');
      const req = store.get(key);
      req.onsuccess = () => resolve(req.result ? (req.result.data as T) : null);
      req.onerror = () => resolve(null);
    });
  } catch {
    const saved = localStorage.getItem(`presta_cache_${key}`);
    return saved ? (JSON.parse(saved) as T) : null;
  }
}
