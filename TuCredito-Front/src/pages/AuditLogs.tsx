import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { getAuditLogs } from '../services/auditService';
import { ShieldCheck, ChevronLeft, ChevronRight } from 'lucide-react';
import { formatDateTime } from '../utils/formatters';

const actionLabels: Record<string, string> = {
  Added: 'Creación',
  Modified: 'Modificación',
  Deleted: 'Eliminación',
};

export function AuditLogs() {
  const [page, setPage] = useState(1);
  const pageSize = 50;

  const { data, isLoading, isError } = useQuery({
    queryKey: ['audit', page],
    queryFn: () => getAuditLogs(page, pageSize),
  });

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.tamano)) : 1;

  return (
    <div className="max-w-6xl mx-auto space-y-6">
      <div className="flex items-center gap-3">
        <ShieldCheck className="h-7 w-7 text-primary-500" />
        <div>
          <h1 className="text-2xl font-bold text-main">Auditoría</h1>
          <p className="text-muted">Trazabilidad de operaciones (quién, qué y cuándo)</p>
        </div>
      </div>

      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        {isLoading ? (
          <div className="p-8 text-center text-muted">Cargando auditoría...</div>
        ) : isError ? (
          <div className="p-8 text-center text-red-400">Error al cargar el historial de auditoría</div>
        ) : data && data.items.length > 0 ? (
          <table className="w-full text-left text-sm">
            <thead className="bg-surfaceHighlight text-muted">
              <tr>
                <th className="px-4 py-3 font-medium">Fecha</th>
                <th className="px-4 py-3 font-medium">Entidad</th>
                <th className="px-4 py-3 font-medium">Acción</th>
                <th className="px-4 py-3 font-medium">ID Entidad</th>
                <th className="px-4 py-3 font-medium">Usuario</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {data.items.map((log) => (
                <tr key={log.id} className="hover:bg-surfaceHighlight/30 transition-colors">
                  <td className="px-4 py-3 text-muted whitespace-nowrap">{formatDateTime(log.timestamp)}</td>
                  <td className="px-4 py-3 font-medium text-main">{log.entityName}</td>
                  <td className="px-4 py-3">
                    <span
                      className={`inline-flex items-center px-2 py-0.5 rounded text-xs font-medium ${
                        log.action === 'Added'
                          ? 'bg-green-500/10 text-green-500'
                          : log.action === 'Deleted'
                          ? 'bg-red-500/10 text-red-500'
                          : 'bg-blue-500/10 text-blue-500'
                      }`}
                    >
                      {actionLabels[log.action] || log.action}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-muted">{log.entityId}</td>
                  <td className="px-4 py-3 text-muted">{log.userId}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <div className="p-8 text-center text-muted">No hay registros de auditoría</div>
        )}
      </div>

      {data && data.total > 0 && (
        <div className="flex items-center justify-between">
          <p className="text-sm text-muted">
            {data.total} registros · Página {page} de {totalPages}
          </p>
          <div className="flex gap-2">
            <button
              onClick={() => setPage((p) => Math.max(1, p - 1))}
              disabled={page <= 1}
              className="flex items-center gap-1 px-3 py-2 rounded-lg border border-border text-sm text-muted hover:bg-surfaceHighlight disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <ChevronLeft className="h-4 w-4" /> Anterior
            </button>
            <button
              onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
              disabled={page >= totalPages}
              className="flex items-center gap-1 px-3 py-2 rounded-lg border border-border text-sm text-muted hover:bg-surfaceHighlight disabled:opacity-50 disabled:cursor-not-allowed"
            >
              Siguiente <ChevronRight className="h-4 w-4" />
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
