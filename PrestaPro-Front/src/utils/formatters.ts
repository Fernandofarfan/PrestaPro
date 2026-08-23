export const formatCurrency = (amount: number, currency: string = 'ARS'): string => {
  if (isNaN(amount) || amount === null || amount === undefined) return '$ 0';
  
  const currCode = (currency || 'ARS').toUpperCase();
  const localeMap: Record<string, string> = {
    ARS: 'es-AR',
    USD: 'en-US',
    EUR: 'es-ES',
    COP: 'es-CO',
    MXN: 'es-MX',
    CLP: 'es-CL',
    PEN: 'es-PE'
  };

  const locale = localeMap[currCode] || 'es-AR';
  const hasDecimals = amount % 1 !== 0;

  try {
    return new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: currCode,
      minimumFractionDigits: hasDecimals ? 2 : 0,
      maximumFractionDigits: 2,
    }).format(amount);
  } catch {
    return `$ ${amount.toLocaleString('es-AR', { minimumFractionDigits: hasDecimals ? 2 : 0, maximumFractionDigits: 2 })}`;
  }
};

export const formatDate = (date: string | Date, options?: Intl.DateTimeFormatOptions): string => {
  if (!date) return '-';
  const d = new Date(date);
  const defaultOptions: Intl.DateTimeFormatOptions = {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  };
  return d.toLocaleDateString('es-AR', options || defaultOptions);
};

export const formatDateTime = (date: string | Date): string => {
  if (!date) return '-';
  const d = new Date(date);
  return d.toLocaleString('es-AR', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  });
};

export const calculateDaysToMaturity = (date: string | Date): number => {
  const targetDate = new Date(date);
  const today = new Date();
  
  // Reset hours to compare dates only
  targetDate.setHours(0, 0, 0, 0);
  today.setHours(0, 0, 0, 0);
  
  const diffTime = targetDate.getTime() - today.getTime();
  const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));
  return diffDays;
};
