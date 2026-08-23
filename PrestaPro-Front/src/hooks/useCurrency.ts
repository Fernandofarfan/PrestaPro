import { useMemo, useCallback } from 'react';
import { useAuth } from '../context/AuthContext';

export type SupportedCurrency = 'ARS' | 'USD' | 'COP' | 'MXN' | 'EUR' | 'CLP' | 'PEN';

interface CurrencyFormatOptions {
  currency?: string;
  decimals?: number;
  showCode?: boolean;
}

export const useCurrency = () => {
  const { user } = useAuth();
  const defaultCurrency = 'ARS';

  const formatMoney = useCallback(
    (amount: number | null | undefined, options?: CurrencyFormatOptions) => {
      const val = typeof amount === 'number' && !isNaN(amount) ? amount : 0;
      const curr = (options?.currency || defaultCurrency).toUpperCase();
      const decimals = options?.decimals !== undefined ? options.decimals : 2;

      let prefix = '$';
      let locale = 'es-AR';

      switch (curr) {
        case 'USD':
          prefix = 'US$ ';
          locale = 'en-US';
          break;
        case 'EUR':
          prefix = '€ ';
          locale = 'es-ES';
          break;
        case 'COP':
          prefix = 'COP$ ';
          locale = 'es-CO';
          break;
        case 'MXN':
          prefix = 'MX$ ';
          locale = 'es-MX';
          break;
        case 'CLP':
          prefix = 'CLP$ ';
          locale = 'es-CL';
          break;
        case 'PEN':
          prefix = 'S/ ';
          locale = 'es-PE';
          break;
        case 'ARS':
        default:
          prefix = '$ ';
          locale = 'es-AR';
          break;
      }

      const formattedNumber = new Intl.NumberFormat(locale, {
        minimumFractionDigits: decimals,
        maximumFractionDigits: decimals,
      }).format(val);

      return `${prefix}${formattedNumber}`;
    },
    [defaultCurrency]
  );

  return useMemo(
    () => ({
      formatMoney,
      defaultCurrency,
      userCompany: user?.nombreFantasia || 'PrestaPro',
    }),
    [formatMoney, defaultCurrency, user?.nombreFantasia]
  );
};
