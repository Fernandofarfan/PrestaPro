import React, { useRef, useState, useEffect } from 'react';
import { X, Check, RotateCcw, PenTool, ShieldCheck } from 'lucide-react';

interface DigitalSignatureModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSaveSignature: (signatureDataUrl: string, signatoryRole: 'Prestatario' | 'Garante' | 'Prestamista') => void;
  signatoryName: string;
  defaultRole?: 'Prestatario' | 'Garante' | 'Prestamista';
}

export const DigitalSignatureModal: React.FC<DigitalSignatureModalProps> = ({
  isOpen,
  onClose,
  onSaveSignature,
  signatoryName,
  defaultRole = 'Prestatario',
}) => {
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const [isDrawing, setIsDrawing] = useState(false);
  const [hasDrawn, setHasDrawn] = useState(false);
  const [role, setRole] = useState<'Prestatario' | 'Garante' | 'Prestamista'>(defaultRole);

  useEffect(() => {
    if (isOpen) {
      setHasDrawn(false);
      setTimeout(() => {
        const canvas = canvasRef.current;
        if (canvas) {
          const ctx = canvas.getContext('2d');
          if (ctx) {
            ctx.clearRect(0, 0, canvas.width, canvas.height);
            ctx.lineWidth = 2.5;
            ctx.lineCap = 'round';
            ctx.lineJoin = 'round';
            ctx.strokeStyle = '#0f172a';
          }
        }
      }, 50);
    }
  }, [isOpen]);

  const startDrawing = (e: React.MouseEvent<HTMLCanvasElement> | React.TouchEvent<HTMLCanvasElement>) => {
    setIsDrawing(true);
    setHasDrawn(true);
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const rect = canvas.getBoundingClientRect();
    const x = 'touches' in e ? e.touches[0].clientX - rect.left : e.clientX - rect.left;
    const y = 'touches' in e ? e.touches[0].clientY - rect.top : e.clientY - rect.top;

    ctx.beginPath();
    ctx.moveTo(x, y);
  };

  const draw = (e: React.MouseEvent<HTMLCanvasElement> | React.TouchEvent<HTMLCanvasElement>) => {
    if (!isDrawing) return;
    const canvas = canvasRef.current;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const rect = canvas.getBoundingClientRect();
    const x = 'touches' in e ? e.touches[0].clientX - rect.left : e.clientX - rect.left;
    const y = 'touches' in e ? e.touches[0].clientY - rect.top : e.clientY - rect.top;

    ctx.lineTo(x, y);
    ctx.stroke();
  };

  const stopDrawing = () => {
    setIsDrawing(false);
  };

  const clearCanvas = () => {
    const canvas = canvasRef.current;
    if (canvas) {
      const ctx = canvas.getContext('2d');
      if (ctx) {
        ctx.clearRect(0, 0, canvas.width, canvas.height);
      }
    }
    setHasDrawn(false);
  };

  const handleSave = () => {
    const canvas = canvasRef.current;
    if (!canvas || !hasDrawn) return;
    const dataUrl = canvas.toDataURL('image/png');
    onSaveSignature(dataUrl, role);
    onClose();
  };

  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/70 backdrop-blur-xs animate-in fade-in duration-150">
      <div className="w-full max-w-lg bg-surface border border-border rounded-2xl shadow-2xl overflow-hidden flex flex-col">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-border bg-surfaceHighlight/50">
          <div className="flex items-center space-x-3">
            <div className="p-2 rounded-xl bg-primary-500/10 text-primary-400">
              <PenTool className="w-5 h-5" />
            </div>
            <div>
              <h3 className="text-base font-semibold text-main">Firma Digital Manuscrita</h3>
              <p className="text-xs text-muted">Estampado legal en contratos y pagarés</p>
            </div>
          </div>
          <button onClick={onClose} className="p-1.5 rounded-lg text-muted hover:text-main hover:bg-surfaceHighlight">
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Content */}
        <div className="p-6 space-y-4">
          <div className="flex items-center justify-between text-sm">
            <div>
              <span className="text-muted">Firmante: </span>
              <strong className="text-main">{signatoryName}</strong>
            </div>
            <div className="flex items-center space-x-2">
              <span className="text-xs text-muted">Rol:</span>
              <select
                value={role}
                onChange={e => setRole(e.target.value as typeof role)}
                className="bg-surfaceHighlight border border-border rounded-lg text-xs px-2.5 py-1 text-main focus:outline-none focus:ring-1 focus:ring-primary-500"
              >
                <option value="Prestatario">Prestatario Titular</option>
                <option value="Garante">Garante Fiador</option>
                <option value="Prestamista">Entidad Prestamista</option>
              </select>
            </div>
          </div>

          {/* Canvas Area */}
          <div className="relative rounded-xl border-2 border-dashed border-border bg-white overflow-hidden shadow-inner flex items-center justify-center">
            <canvas
              ref={canvasRef}
              width={460}
              height={200}
              onMouseDown={startDrawing}
              onMouseMove={draw}
              onMouseUp={stopDrawing}
              onMouseLeave={stopDrawing}
              onTouchStart={startDrawing}
              onTouchMove={draw}
              onTouchEnd={stopDrawing}
              className="cursor-crosshair touch-none w-full h-[200px]"
            />
            {!hasDrawn && (
              <div className="absolute inset-0 pointer-events-none flex flex-col items-center justify-center text-slate-400">
                <PenTool className="w-8 h-8 mb-2 opacity-40 animate-pulse" />
                <p className="text-xs font-medium">Dibuje o firme aquí con el dedo o mouse</p>
                <p className="text-[10px] text-slate-300">Línea de firma legal</p>
              </div>
            )}
          </div>

          {/* Security Notice */}
          <div className="flex items-start space-x-2 p-3 rounded-xl bg-surfaceHighlight/50 border border-border/70 text-xs text-muted">
            <ShieldCheck className="w-4 h-4 text-emerald-400 shrink-0 mt-0.5" />
            <div>
              La firma quedará encriptada y vinculada a la fecha ({new Date().toLocaleDateString()}) con valor probatorio en el documento PDF.
            </div>
          </div>
        </div>

        {/* Footer */}
        <div className="flex items-center justify-between px-6 py-4 border-t border-border bg-surfaceHighlight/30">
          <button
            onClick={clearCanvas}
            className="flex items-center space-x-1.5 px-3 py-2 text-xs font-medium text-muted hover:text-main hover:bg-surfaceHighlight rounded-xl transition-colors"
          >
            <RotateCcw className="w-3.5 h-3.5" />
            <span>Limpiar Trazo</span>
          </button>
          <div className="flex items-center space-x-3">
            <button
              onClick={onClose}
              className="px-4 py-2 text-xs font-medium text-muted hover:text-main rounded-xl hover:bg-surfaceHighlight"
            >
              Cancelar
            </button>
            <button
              onClick={handleSave}
              disabled={!hasDrawn}
              className={`flex items-center space-x-1.5 px-4 py-2 rounded-xl text-xs font-semibold shadow-md transition-all ${
                hasDrawn
                  ? 'bg-primary-600 hover:bg-primary-500 text-white shadow-primary-600/30'
                  : 'bg-surfaceHighlight text-muted cursor-not-allowed opacity-50'
              }`}
            >
              <Check className="w-4 h-4" />
              <span>Guardar Firma</span>
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
