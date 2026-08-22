import api from '../lib/axios';
import { CashflowForecastDTO, VintageAnalysisDTO, PortfolioPerformanceDTO } from '../types';

export const getCashflowForecast = async (): Promise<CashflowForecastDTO> => {
  const response = await api.get<CashflowForecastDTO>('/analytics/cashflow-forecast');
  return response.data;
};

export const getVintageAnalysis = async (): Promise<VintageAnalysisDTO> => {
  const response = await api.get<VintageAnalysisDTO>('/analytics/vintage-analysis');
  return response.data;
};

export const getPortfolioPerformance = async (): Promise<PortfolioPerformanceDTO> => {
  const response = await api.get<PortfolioPerformanceDTO>('/analytics/portfolio-performance');
  return response.data;
};
