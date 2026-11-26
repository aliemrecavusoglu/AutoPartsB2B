import axios from 'axios';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL
});

//Her isteğe, varsa token'ı otomatik ekle
api.interceptors.request.use((config) => {
    const token = localStorage.getItem('token');
    if (token) {
        config.headers.Authorization = `Bearer ${token}`
    }
    return config;
});

//Token geçersiz/süresi dolmuşsa (401) kullanıcıyı girişe gönder
api.interceptors.response.use(
    (response) => response,
    (error) => {
        const isAuthCall = error.config?.url?.includes('/api/Auth/')
        if (error.response?.status === 401 && !isAuthCall) {
            localStorage.removeItem('token');
            localStorage.removeItem('userId');
            window.location.href = '/login';
        }
        return Promise.reject(error);
    }
);

export default api;