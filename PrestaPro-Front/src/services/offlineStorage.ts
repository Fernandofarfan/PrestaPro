import { OfflineCobroDTO, RutaCobranzaItemDTO } from '../types';

const DB_NAME = 'PrestaPro_OfflineDB';
const DB_VERSION = 1;

const openDB = (): Promise<IDBDatabase> => {
  return new Promise((resolve, reject) => {
    if (!('indexedDB' in window)) {
      reject(new Error('IndexedDB no está soportado en este navegador.'));
      return;
    }

    const request = indexedDB.open(DB_NAME, DB_VERSION);

    request.onupgradeneeded = (event) => {
      const db = (event.target as IDBOpenDBRequest).result;
      if (!db.objectStoreNames.contains('hojaDeRuta')) {
        db.createObjectStore('hojaDeRuta', { keyPath: 'idCuota' });
      }
      if (!db.objectStoreNames.contains('cobrosPendientes')) {
        db.createObjectStore('cobrosPendientes', { keyPath: 'idOffline' });
      }
    };

    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
};

export const offlineStorage = {
  async saveHojaDeRuta(items: RutaCobranzaItemDTO[]): Promise<void> {
    const db = await openDB();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('hojaDeRuta', 'readwrite');
      const store = tx.objectStore('hojaDeRuta');
      store.clear();
      items.forEach((item) => store.put(item));
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
  },

  async getHojaDeRuta(): Promise<RutaCobranzaItemDTO[]> {
    const db = await openDB();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('hojaDeRuta', 'readonly');
      const store = tx.objectStore('hojaDeRuta');
      const request = store.getAll();
      request.onsuccess = () => resolve(request.result || []);
      request.onerror = () => reject(request.error);
    });
  },

  async queueOfflineCobro(cobro: OfflineCobroDTO): Promise<void> {
    const db = await openDB();
    return new Promise((resolve, reject) => {
      const tx = db.transaction(['cobrosPendientes', 'hojaDeRuta'], 'readwrite');
      const cobrosStore = tx.objectStore('cobrosPendientes');
      cobrosStore.put(cobro);

      // Actualizar saldo localmente en la hoja de ruta guardada
      const rutaStore = tx.objectStore('hojaDeRuta');
      const getReq = rutaStore.get(cobro.IdCuota || cobro.idCuota);
      getReq.onsuccess = () => {
        const item = getReq.result as RutaCobranzaItemDTO | undefined;
        if (item) {
          item.saldoPendiente = Math.max(0, (item.saldoPendiente ?? item.montoCuota) - cobro.monto);
          if (item.saldoPendiente === 0) {
            item.estadoCuota = 'Saldada (Offline)';
          }
          rutaStore.put(item);
        }
      };

      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
  },

  async getOfflineCobros(): Promise<OfflineCobroDTO[]> {
    const db = await openDB();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('cobrosPendientes', 'readonly');
      const store = tx.objectStore('cobrosPendientes');
      const request = store.getAll();
      request.onsuccess = () => resolve(request.result || []);
      request.onerror = () => reject(request.error);
    });
  },

  async removeOfflineCobro(idOffline: string): Promise<void> {
    const db = await openDB();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('cobrosPendientes', 'readwrite');
      const store = tx.objectStore('cobrosPendientes');
      store.delete(idOffline);
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
  },

  async clearHojaDeRuta(): Promise<void> {
    const db = await openDB();
    return new Promise((resolve, reject) => {
      const tx = db.transaction('hojaDeRuta', 'readwrite');
      const store = tx.objectStore('hojaDeRuta');
      store.clear();
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
    });
  }
};
