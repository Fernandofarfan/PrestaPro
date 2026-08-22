import { useState, useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { useMutation, useQuery } from '@tanstack/react-query';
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
  Percent,
  Calendar,
  Phone,
  MapPin,
  FileText
} from 'lucide-react';
import { useTheme } from '../hooks/useTheme';
import { updateProfile, UpdateProfileDTO, getProfile } from '../services/authService';
import { useAuth } from '../context/AuthContext';
import { useToast } from '../context/ToastContext';
import api from '../lib/axios';
import { getErrorMessage } from '../utils/apiError';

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
    const { user, login, token } = useAuth();
    const { addToast } = useToast();
    
    const [isChangePasswordOpen, setIsChangePasswordOpen] = useState(false);
    const [showCurrent, setShowCurrent] = useState(false);
    const [showNew, setShowNew] = useState(false);
    const [showConfirm, setShowConfirm] = useState(false);

    const [isEditProfileOpen, setIsEditProfileOpen] = useState(false);
    const [isEditBusinessOpen, setIsEditBusinessOpen] = useState(false);
    const [profileError, setProfileError] = useState('');

    const { data: fullProfile } = useQuery({
      queryKey: ['fullProfile'],
      queryFn: getProfile,
      initialData: user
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
            tasaMoraDiaria: fullProfile?.tasaMoraDiaria || 1,
            diasGracia: fullProfile?.diasGracia || 0,
            politicaCobranza: fullProfile?.politicaCobranza || ''
        }
    });

    useEffect(() => {
        if (fullProfile) {
            resetProfile({
                nombre: fullProfile.nombre,
                apellido: fullProfile.apellido,
                email: fullProfile.correo,
                usuario: fullProfile.usuario,
                nombreFantasia: fullProfile.nombreFantasia || '',
                cuit: fullProfile.cuit || '',
                direccion: fullProfile.direccion || '',
                telefono: fullProfile.telefono || '',
                tasaMoraDiaria: fullProfile.tasaMoraDiaria || 1,
                diasGracia: fullProfile.diasGracia || 0,
                politicaCobranza: fullProfile.politicaCobranza || ''
            });
        }
    }, [fullProfile, resetProfile]);

    const profileMutation = useMutation({
        mutationFn: async (data: UpdateProfileDTO) => {
            await updateProfile(data);
            const response = await api.get('/lenders/me');
            return response.data;
        },
        onSuccess: (updatedUser) => {
            addToast('Configuración actualizada correctamente', 'success');
            if (token) {
                login({ token, prestamista: updatedUser });
            }
            setIsEditProfileOpen(false);
            setIsEditBusinessOpen(false);
            setProfileError('');
        },
        onError: (error: Error) => {
            const msg = getErrorMessage(error, 'Error al actualizar configuración');
            setProfileError(msg);
            addToast(msg, 'error');
        }
    });

    const onSubmitProfile = (data: ProfileFormData) => {
        profileMutation.mutate(data);
    };

    const mutation = useMutation({
        mutationFn: updateProfile,
        onSuccess: () => {
            addToast('Contraseña actualizada correctamente', 'success');
            reset();
            setIsChangePasswordOpen(false);
        },
        onError: (error: Error) => {
            addToast(getErrorMessage(error, "Error al actualizar la contraseña"), 'error');
        }
    });

    const onSubmitPassword = (data: PasswordFormData) => {
        if (data.nuevaContrasenia !== data.confirmarContrasenia) {
            return; 
        }
        mutation.mutate({
            contraseniaActual: data.contraseniaActual,
            nuevaContrasenia: data.nuevaContrasenia
        });
    };

    const newPassword = watch("nuevaContrasenia");

  return (
    <div className="max-w-4xl mx-auto space-y-6">
      <div className="mb-8">
        <h1 className="text-2xl font-bold text-main">Configuración del Sistema</h1>
        <p className="text-muted">Administra tus datos personales, razón social, parámetros comerciales de mora y seguridad.</p>
      </div>

      {/* Perfil Personal */}
      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        <div className="p-6 border-b border-border">
          <h2 className="text-lg font-semibold text-main flex items-center gap-2">
            <User className="h-5 w-5 text-primary-500" />
            Perfil Personal
          </h2>
        </div>
        <div className="p-6 space-y-4">
           <div className="flex items-center justify-between py-2">
              <div>
                <p className="font-medium text-main">{fullProfile?.nombre} {fullProfile?.apellido}</p>
                <p className="text-sm text-muted">Usuario: @{fullProfile?.usuario} | Email: {fullProfile?.correo}</p>
              </div>
              <button 
                onClick={() => setIsEditProfileOpen(!isEditProfileOpen)}
                className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main font-medium"
              >
                {isEditProfileOpen ? 'Cancelar' : 'Editar'}
              </button>
           </div>

           {isEditProfileOpen && (
               <form onSubmit={handleSubmitProfile(onSubmitProfile)} className="mt-4 space-y-4 p-4 bg-surfaceHighlight/30 rounded-xl border border-border animate-in fade-in slide-in-from-top-2 relative">
                   <div className="grid grid-cols-2 gap-4">
                       <div>
                           <label className="block text-sm font-medium text-muted mb-1">Nombre</label>
                           <input 
                               {...registerProfile("nombre", { required: "El nombre es requerido" })}
                               className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main focus:border-primary-500 focus:ring-1 focus:ring-primary-500 transition-colors"
                           />
                           {errorsProfile.nombre && <span className="text-xs text-red-400 mt-1">{errorsProfile.nombre.message}</span>}
                       </div>
                       <div>
                           <label className="block text-sm font-medium text-muted mb-1">Apellido</label>
                           <input 
                               {...registerProfile("apellido", { required: "El apellido es requerido" })}
                               className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main focus:border-primary-500 focus:ring-1 focus:ring-primary-500 transition-colors"
                           />
                           {errorsProfile.apellido && <span className="text-xs text-red-400 mt-1">{errorsProfile.apellido.message}</span>}
                       </div>
                   </div>

                   <div className="grid grid-cols-2 gap-4">
                     <div>
                         <label className="block text-sm font-medium text-muted mb-1">Correo Electrónico</label>
                         <input 
                             type="email"
                             {...registerProfile("email", { required: "El correo es requerido" })}
                             className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main focus:border-primary-500 focus:ring-1 focus:ring-primary-500 transition-colors"
                         />
                     </div>

                     <div>
                         <label className="block text-sm font-medium text-muted mb-1">Usuario</label>
                         <input 
                             {...registerProfile("usuario", { required: "El usuario es requerido" })}
                             className="w-full bg-surface/50 border border-border rounded-lg px-4 py-2 text-main focus:border-primary-500 focus:ring-1 focus:ring-primary-500 transition-colors"
                         />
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
                           className="bg-primary-600 hover:bg-primary-700 text-white px-6 py-2 rounded-lg transition-colors shadow-lg shadow-primary-500/20 flex items-center gap-2 disabled:opacity-50"
                       >
                           {profileMutation.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <Check className="h-4 w-4" />}
                           Guardar Perfil
                       </button>
                   </div>
               </form>
           )}
        </div>
      </div>

      {/* Configuración Comercial, Fiscal y Políticas de Mora */}
      <div className="glass-panel rounded-xl border border-border overflow-hidden">
        <div className="p-6 border-b border-border flex items-center justify-between">
          <h2 className="text-lg font-semibold text-main flex items-center gap-2">
            <Building2 className="h-5 w-5 text-primary-500" />
            Configuración Comercial, Fiscal y Mora
          </h2>
          <button 
            onClick={() => setIsEditBusinessOpen(!isEditBusinessOpen)}
            className="px-4 py-2 rounded-lg border border-border text-sm hover:bg-surfaceHighlight transition-colors text-main font-medium"
          >
            {isEditBusinessOpen ? 'Cancelar' : 'Configurar'}
          </button>
        </div>

        <div className="p-6 space-y-4">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm">
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <span className="text-xs text-muted block">Nombre Comercial / Fantasía:</span>
              <span className="font-semibold text-main">{fullProfile?.nombreFantasia || 'PrestaPro'}</span>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <span className="text-xs text-muted block">CUIT / Identificación Fiscal:</span>
              <span className="font-semibold text-main">{fullProfile?.cuit || 'Sin CUIT configurado'}</span>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <span className="text-xs text-muted block">Dirección Legal:</span>
              <span className="font-semibold text-main">{fullProfile?.direccion || 'Sin dirección configurada'}</span>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <span className="text-xs text-muted block">Teléfono / WhatsApp Oficial:</span>
              <span className="font-semibold text-main">{fullProfile?.telefono || 'Sin teléfono configurado'}</span>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <span className="text-xs text-muted block">Tasa de Mora Diaria Predeterminada:</span>
              <span className="font-semibold text-amber-400">{fullProfile?.tasaMoraDiaria || 1}% diario</span>
            </div>
            <div className="p-3 bg-surfaceHighlight/30 rounded-lg border border-border">
              <span className="text-xs text-muted block">Días de Gracia antes de Mora:</span>
              <span className="font-semibold text-emerald-400">{fullProfile?.diasGracia || 0} días</span>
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
            Seguridad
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
    </div>
  );
}
