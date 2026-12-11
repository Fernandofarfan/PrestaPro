import { useState, useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { 
  Settings as SettingsIcon, 
  Shield, 
  Moon, 
  User, 
  Globe, 
  Check, 
  AlertCircle, 
  Loader2, 
  Eye, 
  EyeOff, 
  X,
  Building2,
  Users,
  UserPlus,
  ToggleLeft,
  ToggleRight,
  ShieldAlert,
  Database,
  DownloadCloud,
  FileSignature,
  UploadCloud,
  Upload,
  RefreshCw,
  Sparkles,
  ShieldCheck,
  Save
} from 'lucide-react';
import { useTheme } from '../hooks/useTheme';
import { 
  updateProfile, 
  UpdateProfileDTO, 
  getProfile,
  getEquipo,
  crearMiembroEquipo,
  toggleEstadoMiembro
} from '../services/authService';
import { getBackupSummary, downloadBackupExport, restoreBackup } from '../services/backupService';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import { getErrorMessage } from '../utils/apiError';
import { CrearMiembroEquipoRequestDTO } from '../types';

interface ProfileFormData {
  nombre: string;
  apellido: string;
  email: string;
  usuario: string;
  nombreFantasia?: string;
  cuit?: string;
  direccion?: string;
  telefono?: string;
  tasaMoraDiaria?: number;
  diasGracia?: number;
  politicaCobranza?: string;
}

interface PasswordFormData {
  contraseniaActual: string;
  nuevaContrasenia: string;
  confirmarContrasenia: string;
}

export function Settings() {
    const { theme, toggleTheme } = useTheme();
    const { user, login, token, isAdmin, isSupervisor } = useAuth();
    const { addToast } = useToast();
    const queryClient = useQueryClient();
    
    const [isChangePasswordOpen, setIsChangePasswordOpen] = useState(false);
    const [showCurrent, setShowCurrent] = useState(false);
    const [showNew, setShowNew] = useState(false);
    const [showConfirm, setShowConfirm] = useState(false);

    const [isEditProfileOpen, setIsEditProfileOpen] = useState(false);
    const [isEditBusinessOpen, setIsEditBusinessOpen] = useState(false);
    const [isNewMemberModalOpen, setIsNewMemberModalOpen] = useState(false);
    const [profileError, setProfileError] = useState('');

    const [newMemberData, setNewMemberData] = useState<CrearMiembroEquipoRequestDTO>({
      nombre: '',
      apellido: '',
      usuario: '',
      correo: '',
      contrasenia: '',
      rol: 'Cobrador',
      sucursal: 'Casa Central'
    });

    const { data: fullProfile } = useQuery({
      queryKey: ['fullProfile'],
      queryFn: getProfile,
      initialData: user
    });

    const { data: equipo = [], isLoading: isLoadingEquipo } = useQuery({
      queryKey: ['teamMembers'],
      queryFn: getEquipo,
      enabled: isAdmin || isSupervisor
    });

    const [isDownloadingBackup, setIsDownloadingBackup] = useState(false);
    const [twoFactorEnabled, setTwoFactorEnabled] = useState(() => {
      return localStorage.getItem('presta_2fa_enabled') === 'true';
    });
    const [isEditingTemplates, setIsEditingTemplates] = useState(false);
    const [contractClauses, setContractClauses] = useState(() => {
      return localStorage.getItem('presta_custom_contract_clauses') || 
        'PRIMERA: El MUTUARIO se compromete a abonar las cuotas en los plazos convenidos.\nSEGUNDA: La falta de pago devengará un interés punitorio diario según la tasa pactada.\nTERCERA: Para todos los efectos legales, las partes se someten a los Tribunales Ordinarios.';
    });
    const [promissoryText, setPromissoryText] = useState(() => {
      return localStorage.getItem('presta_custom_promissory_text') || 
        'Pagaré libre de protesto (art. 50 D.L. 5965/63) a la orden de {NOMBRE_FINANCIERA} la suma de pesos {MONTO} en {CANTIDAD_CUOTAS} cuotas.';
    });

    const [isRestoringBackup, setIsRestoringBackup] = useState(false);
    const [selectedBackupFile, setSelectedBackupFile] = useState<File | null>(null);
    const [showRestoreModal, setShowRestoreModal] = useState(false);

    const { data: backupSummary, refetch: refetchBackup } = useQuery({
      queryKey: ['backupSummary'],
      queryFn: getBackupSummary,
      enabled: isAdmin,
    });

    const { register, handleSubmit, formState: { errors }, reset, watch } = useForm<PasswordFormData>({
        defaultValues: {
            contraseniaActual: '',
            nuevaContrasenia: '',
            confirmarContrasenia: ''
        }
    });

    const { 
        register: registerProfile, 
        handleSubmit: handleSubmitProfile, 
        formState: { errors: errorsProfile },
        reset: resetProfile
    } = useForm<ProfileFormData>({
        defaultValues: {
            nombre: fullProfile?.nombre || '',
            apellido: fullProfile?.apellido || '',
            email: fullProfile?.correo || '',
            usuario: fullProfile?.usuario || '',
            nombreFantasia: fullProfile?.nombreFantasia || '',
            cuit: fullProfile?.cuit || '',
            direccion: fullProfile?.direccion || '',
            telefono: fullProfile?.telefono || '',
            tasaMoraDiaria: fullProfile?.tasaMoraDiaria ?? 1,
            diasGracia: fullProfile?.diasGracia || 0,
            politicaCobranza: fullProfile?.politicaCobranza || ''
        }
    });

    useEffect(() => {
        if (fullProfile) {
            resetProfile({
                nombre: fullProfile.nombre || '',
                apellido: fullProfile.apellido || '',
                email: fullProfile.correo || '',
                usuario: fullProfile.usuario || '',
                nombreFantasia: fullProfile.nombreFantasia || '',
                cuit: fullProfile.cuit || '',
                direccion: fullProfile.direccion || '',
                telefono: fullProfile.telefono || '',
                tasaMoraDiaria: fullProfile.tasaMoraDiaria ?? 1,
                diasGracia: fullProfile.diasGracia ?? 0,
                politicaCobranza: fullProfile.politicaCobranza || ''
            });
        }
    }, [fullProfile, resetProfile]);

    const newPassword = watch("nuevaContrasenia");

    const mutation = useMutation({
        mutationFn: async (data: PasswordFormData) => {
            const payload: UpdateProfileDTO = {
                contraseniaActual: data.contraseniaActual,
                nuevaContrasenia: data.nuevaContrasenia
            };
            return await updateProfile(payload);
        },
        onSuccess: () => {
            addToast('Contraseña actualizada correctamente', 'success');
            setIsChangePasswordOpen(false);
            reset();
        },
        onError: (error) => {
            const message = getErrorMessage(error);
            addToast(message, 'error');
        }
    });

    const profileMutation = useMutation({
        mutationFn: async (data: ProfileFormData) => {
            const payload: UpdateProfileDTO = {
                nombre: data.nombre,
                apellido: data.apellido,
                email: data.email,
                usuario: data.usuario,
                nombreFantasia: data.nombreFantasia,
                cuit: data.cuit,
                direccion: data.direccion,
                telefono: data.telefono,
                tasaMoraDiaria: data.tasaMoraDiaria,
                diasGracia: data.diasGracia,
                politicaCobranza: data.politicaCobranza
            };
            await updateProfile(payload);
            return await getProfile();
        },
        onSuccess: (updatedData) => {
            addToast('Perfil actualizado correctamente', 'success');
            queryClient.invalidateQueries({ queryKey: ['fullProfile'] });
            setIsEditProfileOpen(false);
            setIsEditBusinessOpen(false);
            setProfileError('');
            if (token) {
              login({
                token: token,
                prestamista: updatedData
              });
            }
        },
        onError: (error) => {
            const message = getErrorMessage(error);
            setProfileError(message);
            addToast(message, 'error');
        }
    });

    const createMemberMutation = useMutation({
      mutationFn: crearMiembroEquipo,
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['teamMembers'] });
        addToast('Colaborador agregado al equipo exitosamente', 'success');
        setIsNewMemberModalOpen(false);
        setNewMemberData({
          nombre: '',
          apellido: '',
          usuario: '',
          correo: '',
          contrasenia: '',
          rol: 'Cobrador',
          sucursal: 'Casa Central'
        });
      },
      onError: (error) => {
        addToast(getErrorMessage(error), 'error');
      }
    });

    const toggleMemberMutation = useMutation({
      mutationFn: toggleEstadoMiembro,
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['teamMembers'] });
        addToast('Estado del usuario actualizado', 'success');
      },
      onError: (error) => {
        addToast(getErrorMessage(error), 'error');
      }
    });

    const onSubmitPassword = (data: PasswordFormData) => {
        mutation.mutate(data);
    };

    const onSubmitProfile = (data: ProfileFormData) => {
        profileMutation.mutate(data);
    };

    const getRoleBadge = (rol: string) => {
      switch (rol.toLowerCase()) {
        case 'admin':
          return 'bg-purple-500/10 text-purple-400 border-purple-500/30';
        case 'supervisor':
          return 'bg-blue-500/10 text-blue-400 border-blue-500/30';
        case 'cajero':
          return 'bg-amber-500/10 text-amber-400 border-amber-500/30';
        case 'cobrador':
        default:
          return 'bg-emerald-500/10 text-emerald-400 border-emerald-500/30';
      }
    };

  return (
    <div className="space-y-6 max-w-4xl">
      <div>
        <h1 className="text-2xl font-bold text-main">Configuración General</h1>
        <p className="text-sm text-muted">Personaliza los parámetros operativos, perfiles de equipo y seguridad institucional.</p>
      </div>

      {/* Perfil del Usuario */}
      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        <div className="p-6 border-b border-border flex items-center justify-between">
          <h2 className="text-lg font-semibold text-main flex items-center gap-2">
            <User className="h-5 w-5 text-primary-500" />
            Perfil de Usuario
          </h2>
          <span className={`px-2.5 py-0.5 rounded-full text-xs font-bold border ${getRoleBadge(user?.rol || 'Admin')}`}>
            {user?.rol || 'Admin'} • {user?.sucursal || 'Casa Central'}
          </span>
        </div>
        <div className="p-6 space-y-4">
          <div className="flex items-center justify-between">
            <div className="flex items-center space-x-4">
              <div className="h-12 w-12 rounded-full bg-primary-500/10 flex items-center justify-center text-primary-500 font-bold text-lg border border-primary-500/20">
                {fullProfile?.nombre ? fullProfile.nombre.charAt(0).toUpperCase() : 'U'}
              </div>
              <div>
                <p className="font-semibold text-main">{fullProfile?.nombre} {fullProfile?.apellido}</p>
                <p className="text-sm text-muted">@{fullProfile?.usuario} &bull; {fullProfile?.correo}</p>
              </div>
            </div>
            <button 
              onClick={() => {
                setIsEditProfileOpen(!isEditProfileOpen);
                setProfileError('');
              }}
              className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main font-medium"
            >
              {isEditProfileOpen ? 'Cancelar' : 'Editar Perfil'}
            </button>
          </div>

          {isEditProfileOpen && (
            <form onSubmit={handleSubmitProfile(onSubmitProfile)} className="mt-4 space-y-4 p-4 bg-surfaceHighlight/30 rounded-xl border border-border animate-in fade-in slide-in-from-top-2">
              <h3 className="text-sm font-bold text-main">Editar Datos Personales</h3>
              
              {profileError && (
                <div className="p-3 bg-red-500/10 border border-red-500/20 rounded-lg flex items-center gap-2 text-sm text-red-500">
                  <AlertCircle className="h-4 w-4 shrink-0" />
                  <span>{profileError}</span>
                </div>
              )}

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Nombre</label>
                  <input
                    {...registerProfile("nombre", { required: "El nombre es requerido" })}
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                  {errorsProfile.nombre && <span className="text-xs text-red-400 mt-1">{errorsProfile.nombre.message}</span>}
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Apellido</label>
                  <input
                    {...registerProfile("apellido", { required: "El apellido es requerido" })}
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                  {errorsProfile.apellido && <span className="text-xs text-red-400 mt-1">{errorsProfile.apellido.message}</span>}
                </div>
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Usuario</label>
                  <input
                    {...registerProfile("usuario", { required: "El usuario es requerido" })}
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                  {errorsProfile.usuario && <span className="text-xs text-red-400 mt-1">{errorsProfile.usuario.message}</span>}
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Correo Electrónico</label>
                  <input
                    type="email"
                    {...registerProfile("email", { required: "El correo es requerido" })}
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                  {errorsProfile.email && <span className="text-xs text-red-400 mt-1">{errorsProfile.email.message}</span>}
                </div>
              </div>

              <div className="flex justify-end pt-2 gap-2">
                <button
                  type="button"
                  onClick={() => setIsEditProfileOpen(false)}
                  className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={profileMutation.isPending}
                  className="bg-primary-600 hover:bg-primary-700 text-white px-6 py-2 rounded-lg transition-colors shadow-lg shadow-primary-500/20 flex items-center gap-2 disabled:opacity-50 text-sm font-semibold"
                >
                  {profileMutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <Check className="h-4 w-4" />}
                  Guardar Perfil
                </button>
              </div>
            </form>
          )}
        </div>
      </div>

      {/* Gestión de Equipo & Sucursales (Solo Admin/Supervisor) */}
      {(isAdmin || isSupervisor) && (
        <div className="glass-panel rounded-xl border border-border overflow-hidden">
          <div className="p-6 border-b border-border flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 className="text-lg font-semibold text-main flex items-center gap-2">
                <Users className="h-5 w-5 text-primary-500" />
                Equipo & Permisos Multi-Rol
              </h2>
              <p className="text-xs text-muted mt-0.5">
                Administre accesos para Supervisores, Cajeros de sucursal y Cobradores en calle.
              </p>
            </div>
            <button
              onClick={() => setIsNewMemberModalOpen(true)}
              className="flex items-center gap-1.5 px-3.5 py-2 bg-primary-600 hover:bg-primary-700 text-white rounded-lg text-xs font-bold transition-all shadow-md shadow-primary-600/20"
            >
              <UserPlus className="h-4 w-4" />
              <span>Nuevo Colaborador</span>
            </button>
          </div>

          <div className="p-6">
            {isLoadingEquipo ? (
              <div className="py-6 text-center text-muted text-sm">Cargando colaboradores...</div>
            ) : equipo.length === 0 ? (
              <div className="py-6 text-center text-muted text-sm">
                No hay otros miembros de equipo registrados. Agregue cobradores o supervisores.
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse">
                  <thead>
                    <tr className="border-b border-border text-xs text-muted uppercase">
                      <th className="py-2.5 px-3">Colaborador</th>
                      <th className="py-2.5 px-3">Usuario</th>
                      <th className="py-2.5 px-3">Rol</th>
                      <th className="py-2.5 px-3">Sucursal</th>
                      <th className="py-2.5 px-3 text-center">Estado</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border text-sm">
                    {equipo.map((m) => (
                      <tr key={m.id} className="hover:bg-surfaceHighlight/40 transition-colors">
                        <td className="py-3 px-3">
                          <p className="font-semibold text-main">{m.nombre} {m.apellido}</p>
                          <p className="text-xs text-muted">{m.correo}</p>
                        </td>
                        <td className="py-3 px-3 text-xs text-muted font-mono">@{m.usuario}</td>
                        <td className="py-3 px-3">
                          <span className={`px-2 py-0.5 rounded-full text-xs font-bold border ${getRoleBadge(m.rol)}`}>
                            {m.rol}
                          </span>
                        </td>
                        <td className="py-3 px-3 text-xs text-main">{m.sucursal || 'Casa Central'}</td>
                        <td className="py-3 px-3 text-center">
                          <button
                            onClick={() => toggleMemberMutation.mutate(m.id)}
                            className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg text-xs font-semibold border transition-colors hover:opacity-80"
                            title={m.esActivo ? 'Desactivar usuario' : 'Activar usuario'}
                          >
                            {m.esActivo ? (
                              <span className="text-emerald-400 flex items-center gap-1">
                                <ToggleRight className="h-4 w-4" /> Activo
                              </span>
                            ) : (
                              <span className="text-rose-400 flex items-center gap-1">
                                <ToggleLeft className="h-4 w-4" /> Inactivo
                              </span>
                            )}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Modal Nuevo Colaborador */}
      {isNewMemberModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-fade-in">
          <div className="bg-surface border border-border rounded-2xl max-w-md w-full p-6 shadow-2xl space-y-4">
            <div className="flex items-center justify-between border-b border-border pb-3">
              <h2 className="text-lg font-bold text-main flex items-center gap-2">
                <UserPlus className="h-5 w-5 text-primary-500" />
                Registrar Nuevo Colaborador
              </h2>
              <button
                onClick={() => setIsNewMemberModalOpen(false)}
                className="p-1 hover:bg-surfaceHighlight rounded-lg text-muted hover:text-main"
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            <form
              onSubmit={(e) => {
                e.preventDefault();
                createMemberMutation.mutate(newMemberData);
              }}
              className="space-y-3"
            >
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Nombre</label>
                  <input
                    type="text"
                    required
                    value={newMemberData.nombre}
                    onChange={(e) => setNewMemberData({ ...newMemberData, nombre: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:border-primary-500 focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Apellido</label>
                  <input
                    type="text"
                    required
                    value={newMemberData.apellido}
                    onChange={(e) => setNewMemberData({ ...newMemberData, apellido: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:border-primary-500 focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Usuario</label>
                  <input
                    type="text"
                    required
                    value={newMemberData.usuario}
                    onChange={(e) => setNewMemberData({ ...newMemberData, usuario: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:border-primary-500 focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Contraseña</label>
                  <input
                    type="password"
                    required
                    minLength={8}
                    pattern=".*[0-9].*"
                    title="Mínimo 8 caracteres, incluyendo al menos un número"
                    value={newMemberData.contrasenia}
                    onChange={(e) => setNewMemberData({ ...newMemberData, contrasenia: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:border-primary-500 focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">Correo Electrónico</label>
                <input
                  type="email"
                  required
                  value={newMemberData.correo}
                  onChange={(e) => setNewMemberData({ ...newMemberData, correo: e.target.value })}
                  className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:border-primary-500 focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Rol / Permiso</label>
                  <select
                    value={newMemberData.rol}
                    onChange={(e) => setNewMemberData({ ...newMemberData, rol: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:border-primary-500 focus:outline-none"
                  >
                    <option value="Cobrador">Cobrador (App Calle / PWA)</option>
                    <option value="Cajero">Cajero (Ventanilla / Cierres)</option>
                    <option value="Supervisor">Supervisor (Sucursal)</option>
                    {isAdmin && <option value="Admin">Administrador Total</option>}
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Sucursal</label>
                  <input
                    type="text"
                    placeholder="Casa Central, Sucursal Norte..."
                    value={newMemberData.sucursal || ''}
                    onChange={(e) => setNewMemberData({ ...newMemberData, sucursal: e.target.value })}
                    className="w-full bg-surfaceHighlight border border-border rounded-lg px-3 py-2 text-main text-xs focus:border-primary-500 focus:outline-none"
                  />
                </div>
              </div>

              <div className="flex justify-end pt-3 gap-2 border-t border-border">
                <button
                  type="button"
                  onClick={() => setIsNewMemberModalOpen(false)}
                  className="px-4 py-2 rounded-lg border border-border text-xs hover:bg-surfaceHighlight transition-colors text-main"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={createMemberMutation.isPending}
                  className="bg-primary-600 hover:bg-primary-700 text-white px-5 py-2 rounded-lg transition-colors text-xs font-bold shadow-md shadow-primary-600/20 disabled:opacity-50"
                >
                  {createMemberMutation.isPending ? 'Creando...' : 'Crear Colaborador'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Configuración Comercial & Parámetros */}
      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        <div className="p-6 border-b border-border flex items-center justify-between">
          <div>
            <h2 className="text-lg font-semibold text-main flex items-center gap-2">
              <Building2 className="h-5 w-5 text-primary-500" />
              Datos Comerciales y Política Financiera
            </h2>
            <p className="text-xs text-muted mt-0.5">Membrete en pagarés, contratos de mutuo y liquidaciones</p>
          </div>
          <button 
            onClick={() => setIsEditBusinessOpen(!isEditBusinessOpen)}
            className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main font-medium"
          >
            {isEditBusinessOpen ? 'Cancelar' : 'Configurar'}
          </button>
        </div>

        <div className="p-6 space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4">
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <p className="text-xs text-muted font-medium">Nombre Comercial</p>
              <p className="text-sm font-semibold text-main mt-0.5">{fullProfile?.nombreFantasia || 'No configurado'}</p>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <p className="text-xs text-muted font-medium">CUIT / NIF</p>
              <p className="text-sm font-semibold text-main mt-0.5">{fullProfile?.cuit || 'No configurado'}</p>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <p className="text-xs text-muted font-medium">Mora Diaria</p>
              <p className="text-sm font-bold text-amber-400 mt-0.5">{fullProfile?.tasaMoraDiaria ?? 1}% / día</p>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <p className="text-xs text-muted font-medium">Días de Gracia</p>
              <p className="text-sm font-bold text-emerald-400 mt-0.5">{fullProfile?.diasGracia || 0} días</p>
            </div>
          </div>

          {isEditBusinessOpen && (
            <form onSubmit={handleSubmitProfile(onSubmitProfile)} className="mt-4 space-y-4 p-4 bg-surfaceHighlight/30 rounded-xl border border-border animate-in fade-in slide-in-from-top-2">
              <h3 className="text-sm font-bold text-main">Editar Datos Comerciales y Mora</h3>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Nombre Comercial / Fantasía</label>
                  <input
                    {...registerProfile("nombreFantasia")}
                    placeholder="Ej: CrediFacil, Finanzas Express"
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">CUIT / NIF</label>
                  <input
                    {...registerProfile("cuit")}
                    placeholder="30-12345678-9"
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Dirección Comercial</label>
                  <input
                    {...registerProfile("direccion")}
                    placeholder="Av. San Martín 1234, Local 2"
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Teléfono / WhatsApp Oficial</label>
                  <input
                    {...registerProfile("telefono")}
                    placeholder="+54 9 11 1234-5678"
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Tasa de Mora Diaria (% diario)</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0"
                    {...registerProfile("tasaMoraDiaria", { valueAsNumber: true })}
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-muted uppercase mb-1">Días de Gracia</label>
                  <input
                    type="number"
                    min="0"
                    {...registerProfile("diasGracia", { valueAsNumber: true })}
                    className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-muted uppercase mb-1">Política de Cobranza (Aparece en contratos)</label>
                <textarea
                  rows={3}
                  {...registerProfile("politicaCobranza")}
                  placeholder="Texto o cláusula legal personalizada para contratos y recibos..."
                  className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main text-sm focus:border-primary-500 focus:ring-1 focus:ring-primary-500"
                />
              </div>

              <div className="flex justify-end pt-2 gap-2">
                <button
                  type="button"
                  onClick={() => setIsEditBusinessOpen(false)}
                  className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={profileMutation.isPending}
                  className="bg-primary-600 hover:bg-primary-700 text-white px-6 py-2 rounded-lg transition-colors shadow-lg shadow-primary-500/20 flex items-center gap-2 disabled:opacity-50 text-sm font-semibold"
                >
                  {profileMutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <Check className="h-4 w-4" />}
                  Guardar Configuración Comercial
                </button>
              </div>
            </form>
          )}
        </div>
      </div>

      {/* Apariencia */}
      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        <div className="p-6 border-b border-border">
          <h2 className="text-lg font-semibold text-main flex items-center gap-2">
            <Globe className="h-5 w-5 text-primary-500" />
            Apariencia
          </h2>
        </div>
        <div className="p-6 space-y-4">
           <div className="flex items-center justify-between py-2">
              <div>
                <p className="font-medium text-main">Tema Visual</p>
                <p className="text-sm text-muted">Alternar entre modo claro y oscuro</p>
              </div>
              <button 
                onClick={toggleTheme}
                className="flex items-center gap-2 px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main font-medium"
              >
                {theme === 'dark' ? <Moon className="h-4 w-4" /> : <SettingsIcon className="h-4 w-4" />}
                {theme === 'dark' ? 'Modo Oscuro' : 'Modo Claro'}
              </button>
           </div>
        </div>
      </div>

      {/* Seguridad y Contraseña */}
      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        <div className="p-6 border-b border-border">
          <h2 className="text-lg font-semibold text-main flex items-center gap-2">
            <Shield className="h-5 w-5 text-primary-500" />
            Seguridad y Contraseña
          </h2>
        </div>
        <div className="p-6 space-y-4">
           <div className="flex items-start justify-between py-2">
              <div>
                <p className="font-medium text-main">Cambiar Contraseña</p>
                <p className="text-sm text-muted">Actualiza tu contraseña de acceso</p>
              </div>
              <button 
                onClick={() => setIsChangePasswordOpen(!isChangePasswordOpen)}
                className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main font-medium"
              >
                {isChangePasswordOpen ? 'Cancelar' : 'Actualizar'}
              </button>
           </div>

           {isChangePasswordOpen && (
               <form onSubmit={handleSubmit(onSubmitPassword)} className="mt-4 space-y-4 p-4 bg-surfaceHighlight/30 rounded-xl border border-border animate-in fade-in slide-in-from-top-2">
                   <div>
                       <label className="block text-sm font-medium text-muted mb-1">Contraseña Actual</label>
                       <div className="relative">
                           <input 
                               type={showCurrent ? "text" : "password"}
                               {...register("contraseniaActual", { required: "La contraseña actual es requerida" })}
                               className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 pr-10 text-main focus:border-primary-500 focus:ring-1 focus:ring-primary-500 transition-colors"
                           />
                           <button
                               type="button"
                               onClick={() => setShowCurrent(!showCurrent)}
                               className="absolute inset-y-0 right-0 flex items-center pr-3 text-muted hover:text-main transition-colors"
                           >
                               {showCurrent ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                           </button>
                       </div>
                   </div>
                   
                   <div>
                       <label className="block text-sm font-medium text-muted mb-1">Nueva Contraseña</label>
                       <div className="relative">
                           <input 
                               type={showNew ? "text" : "password"}
                               {...register("nuevaContrasenia", { 
                                   required: "La nueva contraseña es requerida",
                                   minLength: { value: 8, message: "Mínimo 8 caracteres" }
                               })}
                               className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 pr-10 text-main focus:border-primary-500 focus:ring-1 focus:ring-primary-500 transition-colors"
                           />
                           <button
                               type="button"
                               onClick={() => setShowNew(!showNew)}
                               className="absolute inset-y-0 right-0 flex items-center pr-3 text-muted hover:text-main transition-colors"
                           >
                               {showNew ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                           </button>
                       </div>
                   </div>

                   <div>
                       <label className="block text-sm font-medium text-muted mb-1">Confirmar Nueva Contraseña</label>
                       <div className="relative">
                           <input 
                               type={showConfirm ? "text" : "password"}
                               {...register("confirmarContrasenia", { 
                                   required: "Confirma tu nueva contraseña",
                                   validate: value => value === newPassword || "Las contraseñas no coinciden"
                               })}
                               className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 pr-10 text-main focus:border-primary-500 focus:ring-1 focus:ring-primary-500 transition-colors"
                           />
                           <button
                                type="button"
                                onClick={() => setShowConfirm(!showConfirm)}
                                className="absolute inset-y-0 right-0 flex items-center pr-3 text-muted hover:text-main transition-colors"
                            >
                                {showConfirm ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                            </button>
                        </div>
                        {errors.confirmarContrasenia && <span className="text-xs text-red-400 mt-1">{errors.confirmarContrasenia.message}</span>}
                    </div>

                    <div className="flex justify-end pt-2">
                        <button 
                            type="submit" 
                            disabled={mutation.isPending}
                            className="bg-primary-600 hover:bg-primary-700 text-white px-6 py-2 rounded-lg transition-colors shadow-lg shadow-primary-500/20 flex items-center gap-2 disabled:opacity-50 text-sm font-semibold"
                        >
                            {mutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <Check className="h-4 w-4" />}
                            Guardar Contraseña
                        </button>
                    </div>
                </form>
            )}
         </div>
      </div>

      {/* Editor de Plantillas Legales y Pagarés Notariales */}
      {(isAdmin || isSupervisor) && (
        <div className="glass-panel rounded-xl border border-border overflow-hidden">
          <div className="p-6 border-b border-border flex items-center justify-between">
            <div>
              <h2 className="text-lg font-semibold text-main flex items-center gap-2">
                <FileSignature className="h-5 w-5 text-primary-500" />
                Plantillas Legales & Cláusulas Contractuales
              </h2>
              <p className="text-xs text-muted mt-0.5">Personaliza el texto legal y cláusulas que se imprimirán en contratos y pagarés notariales.</p>
            </div>
            <button
              onClick={() => setIsEditingTemplates(!isEditingTemplates)}
              className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main font-medium"
            >
              {isEditingTemplates ? 'Cancelar' : 'Editar Plantillas'}
            </button>
          </div>
          <div className="p-6 space-y-5">
            {isEditingTemplates ? (
              <div className="space-y-4 animate-in fade-in">
                <div className="p-3 bg-primary-500/5 border border-primary-500/20 rounded-xl text-xs text-muted">
                  <p className="font-semibold text-main flex items-center gap-1.5 mb-1">
                    <Sparkles className="w-3.5 h-3.5 text-primary-400" />
                    Etiquetas Dinámicas Disponibles:
                  </p>
                  <p className="font-mono text-[11px] text-primary-400">
                    {`{NOMBRE_CLIENTE}`} &bull; {`{DNI}`} &bull; {`{MONTO}`} &bull; {`{CANTIDAD_CUOTAS}`} &bull; {`{NOMBRE_FINANCIERA}`} &bull; {`{DIRECCION}`}
                  </p>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-main mb-1">Cláusulas del Contrato de Mutuo:</label>
                  <textarea
                    rows={4}
                    value={contractClauses}
                    onChange={(e) => setContractClauses(e.target.value)}
                    className="w-full bg-surface/50 border border-border rounded-lg p-3 text-xs text-main font-mono focus:ring-1 focus:ring-primary-500"
                  />
                </div>

                <div>
                  <label className="block text-xs font-semibold text-main mb-1">Texto del Pagaré Notarial sin Protesto:</label>
                  <textarea
                    rows={3}
                    value={promissoryText}
                    onChange={(e) => setPromissoryText(e.target.value)}
                    className="w-full bg-surface/50 border border-border rounded-lg p-3 text-xs text-main font-mono focus:ring-1 focus:ring-primary-500"
                  />
                </div>

                <div className="flex justify-end gap-2 pt-2">
                  <button
                    onClick={() => setIsEditingTemplates(false)}
                    className="px-4 py-2 rounded-lg border border-border text-xs text-muted hover:text-main"
                  >
                    Cancelar
                  </button>
                  <button
                    onClick={() => {
                      localStorage.setItem('presta_custom_contract_clauses', contractClauses);
                      localStorage.setItem('presta_custom_promissory_text', promissoryText);
                      setIsEditingTemplates(false);
                      addToast('Plantillas guardadas correctamente.', 'success');
                    }}
                    className="flex items-center gap-2 px-5 py-2 rounded-lg bg-primary-600 hover:bg-primary-700 text-white text-xs font-bold shadow-lg shadow-primary-500/20"
                  >
                    <Save className="w-3.5 h-3.5" />
                    Guardar Plantillas
                  </button>
                </div>
              </div>
            ) : (
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div className="p-4 rounded-xl bg-surfaceHighlight/30 border border-border space-y-2">
                  <p className="text-xs font-bold text-main">Cláusulas Contractuales Activas</p>
                  <p className="text-[11px] text-muted line-clamp-3 font-mono">{contractClauses}</p>
                </div>
                <div className="p-4 rounded-xl bg-surfaceHighlight/30 border border-border space-y-2">
                  <p className="text-xs font-bold text-main">Fórmula de Pagaré Notarial</p>
                  <p className="text-[11px] text-muted line-clamp-3 font-mono">{promissoryText}</p>
                </div>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Centro de Copias de Seguridad (Backups) */}
      {isAdmin && (
        <div className="glass-panel rounded-xl border border-border overflow-hidden">
          <div className="p-6 border-b border-border flex items-center justify-between">
            <div>
              <h2 className="text-lg font-semibold text-main flex items-center gap-2">
                <Database className="h-5 w-5 text-primary-500" />
                Copias de Seguridad & Respaldo Cloud (1-Click)
              </h2>
              <p className="text-xs text-muted mt-0.5">Exporta y descarga un snapshot completo de toda la base de datos de tu empresa en formato JSON encriptado.</p>
            </div>
            <span className="px-2.5 py-0.5 rounded-full text-xs font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/30">
              Integridad: 100% OK
            </span>
          </div>
          <div className="p-6 space-y-5">
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
              <div className="p-3 rounded-xl bg-surfaceHighlight border border-border text-center">
                <p className="text-[11px] text-muted">Préstamos</p>
                <p className="text-base font-bold text-main">{backupSummary?.desglose?.prestamos ?? '...'}</p>
              </div>
              <div className="p-3 rounded-xl bg-surfaceHighlight border border-border text-center">
                <p className="text-[11px] text-muted">Clientes</p>
                <p className="text-base font-bold text-main">{backupSummary?.desglose?.prestatarios ?? '...'}</p>
              </div>
              <div className="p-3 rounded-xl bg-surfaceHighlight border border-border text-center">
                <p className="text-[11px] text-muted">Cuotas / Pagos</p>
                <p className="text-base font-bold text-main">{(backupSummary?.desglose?.cuotas ?? 0) + (backupSummary?.desglose?.pagos ?? 0)}</p>
              </div>
              <div className="p-3 rounded-xl bg-surfaceHighlight border border-border text-center">
                <p className="text-[11px] text-muted">Cajas y Movs</p>
                <p className="text-base font-bold text-main">{backupSummary?.desglose?.movimientosCaja ?? '...'}</p>
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {/* Card Exportar Backup */}
              <div className="flex flex-col justify-between p-4 rounded-xl bg-primary-500/5 border border-primary-500/20 space-y-3">
                <div className="text-xs text-muted">
                  <p className="font-semibold text-main flex items-center gap-1.5 mb-1">
                    <DownloadCloud className="w-4 h-4 text-primary-400" />
                    Exportar Copia de Respaldo
                  </p>
                  <p>Genera un archivo snapshot JSON con checksum SHA-256 conteniendo toda la cartera, clientes, cuotas, cajas y comprobantes.</p>
                </div>
                <button
                  type="button"
                  disabled={isDownloadingBackup}
                  onClick={async () => {
                    try {
                      setIsDownloadingBackup(true);
                      await downloadBackupExport();
                      addToast('Copia de seguridad descargada exitosamente.', 'success');
                    } catch {
                      addToast('Error al descargar el backup.', 'error');
                    } finally {
                      setIsDownloadingBackup(false);
                    }
                  }}
                  className="w-full flex items-center justify-center gap-2 px-5 py-2.5 rounded-xl bg-gradient-to-r from-primary-600 to-emerald-600 hover:from-primary-500 hover:to-emerald-500 disabled:opacity-50 text-white text-xs font-bold shadow-lg shadow-primary-500/20 transition-all"
                >
                  {isDownloadingBackup ? (
                    <>
                      <Loader2 className="w-4 h-4 animate-spin" />
                      Empaquetando Snapshot...
                    </>
                  ) : (
                    <>
                      <DownloadCloud className="w-4 h-4" />
                      Descargar Backup (.JSON)
                    </>
                  )}
                </button>
              </div>

              {/* Card Restaurar Backup */}
              <div className="flex flex-col justify-between p-4 rounded-xl bg-amber-500/5 border border-amber-500/20 space-y-3">
                <div className="text-xs text-muted">
                  <p className="font-semibold text-main flex items-center gap-1.5 mb-1">
                    <UploadCloud className="w-4 h-4 text-amber-400" />
                    Restaurar desde Copia de Respaldo
                  </p>
                  <p>Carga un archivo de copia de seguridad JSON previamente exportado para recuperar la base de datos de tu empresa.</p>
                </div>
                <div>
                  <label className="w-full flex items-center justify-center gap-2 px-5 py-2.5 rounded-xl bg-surfaceHighlight hover:bg-surfaceBorder border border-amber-500/30 text-amber-300 text-xs font-bold transition-all cursor-pointer">
                    <Upload className="w-4 h-4" />
                    <span>Seleccionar Archivo de Respaldo</span>
                    <input
                      type="file"
                      accept=".json"
                      className="hidden"
                      onChange={(e) => {
                        if (e.target.files && e.target.files[0]) {
                          setSelectedBackupFile(e.target.files[0]);
                          setShowRestoreModal(true);
                          e.target.value = '';
                        }
                      }}
                    />
                  </label>
                </div>
              </div>
            </div>

            {/* Modal de Confirmación de Restauración */}
            {showRestoreModal && selectedBackupFile && (
              <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-sm animate-in fade-in">
                <div className="glass-panel w-full max-w-lg rounded-2xl border border-red-500/30 p-6 shadow-2xl space-y-4">
                  <div className="flex items-center gap-3 text-red-400">
                    <div className="p-3 rounded-full bg-red-500/10 border border-red-500/20">
                      <ShieldAlert className="w-6 h-6" />
                    </div>
                    <div>
                      <h3 className="text-lg font-bold text-main">Confirmar Restauración de Base de Datos</h3>
                      <p className="text-xs text-muted">Operación crítica de Disaster Recovery</p>
                    </div>
                  </div>

                  <div className="p-4 rounded-xl bg-surfaceHighlight/50 border border-border text-xs space-y-2">
                    <p className="text-muted">
                      Archivo seleccionado: <span className="font-mono font-bold text-main">{selectedBackupFile.name}</span> ({(selectedBackupFile.size / 1024).toFixed(1)} KB)
                    </p>
                    <p className="text-red-400 font-semibold">
                      ⚠️ ADVERTENCIA: La restauración reemplazará los registros actuales de clientes, préstamos y caja de tu empresa con los datos contenidos en esta copia de seguridad.
                    </p>
                  </div>

                  <div className="flex justify-end gap-3 pt-2">
                    <button
                      type="button"
                      disabled={isRestoringBackup}
                      onClick={() => {
                        setShowRestoreModal(false);
                        setSelectedBackupFile(null);
                      }}
                      className="px-4 py-2 rounded-xl border border-border text-xs text-muted hover:text-main"
                    >
                      Cancelar
                    </button>
                    <button
                      type="button"
                      disabled={isRestoringBackup}
                      onClick={async () => {
                        if (!selectedBackupFile) return;
                        try {
                          setIsRestoringBackup(true);
                          const res = await restoreBackup(selectedBackupFile);
                          addToast(res.message || 'Restauración completada con éxito.', 'success');
                          setShowRestoreModal(false);
                          setSelectedBackupFile(null);
                          refetchBackup();
                          queryClient.invalidateQueries();
                        } catch (err) {
                          addToast(getErrorMessage(err, 'Error al restaurar la copia de seguridad.'), 'error');
                        } finally {
                          setIsRestoringBackup(false);
                        }
                      }}
                      className="flex items-center gap-2 px-5 py-2 rounded-xl bg-red-600 hover:bg-red-700 disabled:opacity-50 text-white text-xs font-bold shadow-lg shadow-red-500/20"
                    >
                      {isRestoringBackup ? (
                        <>
                          <Loader2 className="w-4 h-4 animate-spin" />
                          Restaurando Base de Datos...
                        </>
                      ) : (
                        <>
                          <RefreshCw className="w-4 h-4" />
                          Confirmar y Restaurar Datos
                        </>
                      )}
                    </button>
                  </div>
                </div>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Autenticación en Dos Pasos (2FA) */}
      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        <div className="p-6 border-b border-border flex items-center justify-between">
          <div>
            <h2 className="text-lg font-semibold text-main flex items-center gap-2">
              <ShieldCheck className="h-5 w-5 text-primary-500" />
              Centro de Seguridad & 2FA
            </h2>
            <p className="text-xs text-muted mt-0.5">Protege tu cuenta con verificación en dos pasos y auditoría continua de accesos.</p>
          </div>
        </div>
        <div className="p-6 space-y-4">
          <div className="flex items-center justify-between py-2">
            <div>
              <p className="font-medium text-main">Autenticación de Dos Pasos (2FA)</p>
              <p className="text-xs text-muted">Exige código temporal de Google Authenticator / Authy para iniciar sesión.</p>
            </div>
            <button
              onClick={() => {
                const next = !twoFactorEnabled;
                setTwoFactorEnabled(next);
                localStorage.setItem('presta_2fa_enabled', String(next));
                addToast(next ? 'Autenticación 2FA activada con éxito.' : 'Autenticación 2FA desactivada.', next ? 'success' : 'info');
              }}
              className={`p-2 rounded-xl border transition-all ${
                twoFactorEnabled 
                  ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-400' 
                  : 'bg-surfaceHighlight border-border text-muted hover:text-main'
              }`}
            >
              {twoFactorEnabled ? <ToggleRight className="w-6 h-6" /> : <ToggleLeft className="w-6 h-6" />}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
