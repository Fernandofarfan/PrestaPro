export enum LoanStatus {
  Active = 1,
  Finished = 2,
  Deleted = 3,
  Archived = 4,
  Refinanced = 5
}

export enum InstallmentStatus {
  Pending = 1,
  Paid = 2,
  Overdue = 3,
  Rescheduled = 4
}

export enum PaymentFrequency {
  Monthly = 1,
  Biweekly = 2,
  Weekly = 3,
  Daily = 4
}

export enum PaymentMethod {
  Cash = 1,
  Transfer = 2,
  Deposit = 3,
  CashUSD = 4,
  TransferUSD = 5
}

export const getLoanStatusLabel = (status: LoanStatus | number) => {
  switch (status) {
    case LoanStatus.Active: return 'Activo';
    case LoanStatus.Finished: return 'Finalizado';
    case LoanStatus.Deleted: return 'Eliminado';
    case LoanStatus.Archived: return 'Archivado';
    case LoanStatus.Refinanced: return 'Refinanciado';
    default: return 'Desconocido';
  }
};

export const getInstallmentStatusLabel = (status: InstallmentStatus | number) => {
  switch (status) {
    case InstallmentStatus.Pending: return 'Pendiente';
    case InstallmentStatus.Paid: return 'Saldada';
    case InstallmentStatus.Overdue: return 'Vencida';
    case InstallmentStatus.Rescheduled: return 'Reprogramada';
    default: return 'Desconocido';
  }
};

export const getPaymentFrequencyLabel = (freq: PaymentFrequency | number) => {
  switch (freq) {
    case PaymentFrequency.Monthly: return 'Mensual';
    case PaymentFrequency.Biweekly: return 'Quincenal';
    case PaymentFrequency.Weekly: return 'Semanal';
    case PaymentFrequency.Daily: return 'Diario';
    default: return 'Mensual';
  }
};

export const getPaymentMethodLabel = (method: PaymentMethod | number | string | undefined | null) => {
  if (!method && method !== 0) return 'Efectivo';
  
  if (typeof method === 'string') {
    const trimmed = method.trim();
    if (isNaN(Number(trimmed))) {
      return trimmed;
    }
    method = Number(trimmed);
  }

  switch (method) {
    case PaymentMethod.Cash: return 'Efectivo';
    case PaymentMethod.Transfer: return 'Transferencia';
    case PaymentMethod.Deposit: return 'Depósito Bancario';
    case PaymentMethod.CashUSD: return 'Efectivo USD';
    case PaymentMethod.TransferUSD: return 'Transferencia USD';
    default: return String(method);
  }
};
