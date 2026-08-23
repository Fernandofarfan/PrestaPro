import api from '../lib/axios';
import type { PrestamistaLoginResponse, Prestamista, MiembroEquipoDTO, CrearMiembroEquipoRequestDTO } from '../types';

export interface UpdateProfileDTO {
    nombre?: string;
    apellido?: string;
    email?: string;
    usuario?: string;
    contraseniaActual?: string;
    nuevaContrasenia?: string;
    nombreFantasia?: string;
    cuit?: string;
    direccion?: string;
    telefono?: string;
    tasaMoraDiaria?: number;
    diasGracia?: number;
    politicaCobranza?: string;
}

export interface LoginDTO {
    usuario: string;
    contrasenia: string;
}

export const getProfile = async (): Promise<Prestamista> => {
    const response = await api.get<Prestamista>('/lenders/me');
    return response.data;
};

export const updateProfile = async (data: UpdateProfileDTO) => {
    const response = await api.put('/lenders/me', data);
    return response.data;
};

export const login = async (data: LoginDTO): Promise<PrestamistaLoginResponse> => {
    const response = await api.post<PrestamistaLoginResponse>('/lenders/login', data);
    return response.data;
};

export interface PrestamistaRegisterDto {
    nombre: string;
    apellido: string;
    correo: string;
    usuario: string;
    contrasenia: string;
}

export const registerLender = async (data: PrestamistaRegisterDto) => {
    const response = await api.post('/lenders/register', data);
    return response.data;
};

export const recuperarPassword = async (correoOUsuario: string) => {
    const response = await api.post('/lenders/recuperar-password', { correoOUsuario });
    return response.data;
};

export const resetPassword = async (token: string, nuevaContrasenia: string) => {
    const response = await api.post('/lenders/reset-password', { token, nuevaContrasenia });
    return response.data;
};

export const getEquipo = async (): Promise<MiembroEquipoDTO[]> => {
    const response = await api.get<MiembroEquipoDTO[]>('/lenders/team');
    return response.data;
};

export const crearMiembroEquipo = async (dto: CrearMiembroEquipoRequestDTO): Promise<MiembroEquipoDTO> => {
    const response = await api.post<MiembroEquipoDTO>('/lenders/team', dto);
    return response.data;
};

export const toggleEstadoMiembro = async (id: number): Promise<void> => {
    await api.patch(`/lenders/team/${id}/toggle-status`);
};
