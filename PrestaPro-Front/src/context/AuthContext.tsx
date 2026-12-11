/* eslint-disable react-refresh/only-export-components */
import React, { createContext, useContext, useState, useEffect } from 'react';
import { Prestamista, PrestamistaLoginResponse } from '../types';

interface AuthContextType {
  user: Prestamista | null;
  token: string | null;
  login: (data: PrestamistaLoginResponse) => void;
  logout: () => void;
  isAuthenticated: boolean;
  isAdmin: boolean;
  isSupervisor: boolean;
  isCobrador: boolean;
  isCajero: boolean;
  isSuperAdmin: boolean;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

const isTokenExpired = (token: string): boolean => {
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return true;
    const payload = JSON.parse(atob(parts[1].replace(/-/g, '+').replace(/_/g, '/')));
    if (!payload.exp) return false;
    const now = Math.floor(Date.now() / 1000);
    return payload.exp < now;
  } catch {
    return true;
  }
};

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<Prestamista | null>(null);
  const [token, setToken] = useState<string | null>(null);

  useEffect(() => {
    const storedToken = localStorage.getItem('token');
    const storedRefreshToken = localStorage.getItem('refreshToken');
    const storedUser = localStorage.getItem('prestamista');

    if (storedToken && storedUser) {
      if (isTokenExpired(storedToken) && !storedRefreshToken) {
        localStorage.removeItem('token');
        localStorage.removeItem('refreshToken');
        localStorage.removeItem('prestamista');
        setToken(null);
        setUser(null);
      } else {
        setToken(storedToken);
        setUser(JSON.parse(storedUser));
      }
    }
  }, []);

  const login = (data: PrestamistaLoginResponse) => {
    setToken(data.token);
    setUser(data.prestamista);
    localStorage.setItem('token', data.token);
    if (data.refreshToken) {
      localStorage.setItem('refreshToken', data.refreshToken);
    }
    localStorage.setItem('prestamista', JSON.stringify(data.prestamista));
  };

  const logout = () => {
    setToken(null);
    setUser(null);
    localStorage.removeItem('token');
    localStorage.removeItem('refreshToken');
    localStorage.removeItem('prestamista');
  };

  const userRol = user?.rol || 'Admin';
  const isAdmin = userRol.toLowerCase() === 'admin';
  const isSupervisor = userRol.toLowerCase() === 'supervisor';
  const isCobrador = userRol.toLowerCase() === 'cobrador';
  const isCajero = userRol.toLowerCase() === 'cajero';
  const isSuperAdmin = userRol.toLowerCase() === 'superadmin';

  return (
    <AuthContext.Provider
      value={{
        user,
        token,
        login,
        logout,
        isAuthenticated: !!token,
        isAdmin,
        isSupervisor,
        isCobrador,
        isCajero,
        isSuperAdmin,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};
