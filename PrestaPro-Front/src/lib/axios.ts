import axios, { AxiosError, InternalAxiosRequestConfig } from 'axios';

const isDev = import.meta.env.DEV;
const hostname = window.location.hostname;
const apiPort = '5134'; 

const PROD_API_URL = 'https://prestapro-api.onrender.com/api';

const getBaseUrl = () => {
  if (isDev) return `http://${hostname}:${apiPort}/api`;
  
  const envUrl = import.meta.env.VITE_API_URL || PROD_API_URL;
  return envUrl.endsWith('/api') ? envUrl : `${envUrl.replace(/\/$/, '')}/api`;
};

const api = axios.create({
  baseURL: getBaseUrl(),
  headers: {
    'Content-Type': 'application/json',
  },
});

api.interceptors.request.use(
  (config: InternalAxiosRequestConfig) => {
    const token = localStorage.getItem('token');

    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }

    // Agregar clave de idempotencia automática en peticiones mutantes que no la tengan
    if (config.method && ['post', 'put', 'patch'].includes(config.method.toLowerCase())) {
      if (!config.headers['Idempotency-Key']) {
        const idKey = `IDEM-${Date.now()}-${Math.random().toString(36).substring(2, 9)}`;
        config.headers['Idempotency-Key'] = idKey;
      }
    }

    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

let isRefreshing = false;
let failedQueue: Array<{ resolve: (token: string) => void; reject: (err: unknown) => void }> = [];

const processQueue = (error: unknown, token: string | null = null) => {
  failedQueue.forEach((prom) => {
    if (error) {
      prom.reject(error);
    } else if (token) {
      prom.resolve(token);
    }
  });
  failedQueue = [];
};

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as InternalAxiosRequestConfig & { _retry?: boolean };

    if (error.response?.status === 401 && originalRequest && !originalRequest._retry) {
      const refreshToken = localStorage.getItem('refreshToken');

      if (!refreshToken || originalRequest.url?.includes('/lenders/refresh-token') || originalRequest.url?.includes('/lenders/login')) {
        localStorage.removeItem('token');
        localStorage.removeItem('refreshToken');
        localStorage.removeItem('prestamista');
        if (window.location.pathname !== '/login' && window.location.pathname !== '/register') {
          window.location.href = '/login';
        }
        return Promise.reject(error);
      }

      if (isRefreshing) {
        return new Promise((resolve, reject) => {
          failedQueue.push({ resolve, reject });
        })
          .then((token) => {
            originalRequest.headers.Authorization = `Bearer ${token}`;
            return api(originalRequest);
          })
          .catch((err) => Promise.reject(err));
      }

      originalRequest._retry = true;
      isRefreshing = true;

      try {
        const refreshResponse = await axios.post(`${getBaseUrl()}/lenders/refresh-token`, {
          refreshToken,
        });

        const { token: newToken, refreshToken: newRefreshToken, prestamista } = refreshResponse.data;

        localStorage.setItem('token', newToken);
        if (newRefreshToken) localStorage.setItem('refreshToken', newRefreshToken);
        if (prestamista) localStorage.setItem('prestamista', JSON.stringify(prestamista));

        api.defaults.headers.common.Authorization = `Bearer ${newToken}`;
        originalRequest.headers.Authorization = `Bearer ${newToken}`;

        processQueue(null, newToken);
        return api(originalRequest);
      } catch (refreshErr) {
        processQueue(refreshErr, null);
        localStorage.removeItem('token');
        localStorage.removeItem('refreshToken');
        localStorage.removeItem('prestamista');
        if (window.location.pathname !== '/login') {
          window.location.href = '/login';
        }
        return Promise.reject(refreshErr);
      } finally {
        isRefreshing = false;
      }
    }

    return Promise.reject(error);
  }
);

export default api;
