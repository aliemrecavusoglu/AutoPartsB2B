import { defineStore } from 'pinia'
import api from '../api'
import Swal from 'sweetalert2' // Profesyonel bildirim kütüphanesi
import router from '../router'
import * as signalR from '@microsoft/signalr'

let connection = null; // SignalR bağlantısı store state'inde değil, burada tutulur (tek bağlantı olsun diye)

export const useB2bStore = defineStore('b2b', {
    state: () => ({
        products: [],
        cart: [],
        loading: false,
        searchQuery: '',
        selectedCategory: '',
        // Token varsa true yap, yoksa false
        isAuthenticated: !!localStorage.getItem('token'),
        isDarkMode: localStorage.getItem('theme') === 'dark', // Dark mode durumu
        // Tarayıcı hafızasından kullanıcı id değerini alır
        userId: localStorage.getItem('userId') || null,
        discountRate: Number(localStorage.getItem('discountRate') ?? 0)
    }),
    getters: {
        cartCount: (state) => state.cart.reduce((count, item) => count + item.quantity, 0),
        categories: (state) => [...new Set(state.products.map(p => p.category))],

        // İskonto ve Fiyat Hesaplamaları
        cartTotal: (state) => state.cart.reduce((t, i) => t + (i.price * i.quantity), 0),
        discountAmount() {
            return Math.round(this.cartTotal * this.discountRate * 100) / 100;
        },
        netTotal() {
            return this.cartTotal - this.discountAmount;
        },
        filteredProducts: (state) => {
            return state.products.filter(p => {
                const searchLower = state.searchQuery.toLowerCase();
                const matchNameOrOem = p.name.toLowerCase().includes(searchLower) || p.oemCode.toLowerCase().includes(searchLower);
                const matchCategory = state.selectedCategory ? p.category === state.selectedCategory : true;
                return matchNameOrOem && matchCategory;
            });
        }
    },
    actions: {
        //login metodu
        async login(username, password) {
            try {
                const response = await api.post('/api/Auth/login', {
                    username: username,
                    password: password,
                });

                const token = response.data.token;
                const userId = response.data.userId;
                const discountRate = response.data.discountRate ?? 0;

                localStorage.setItem('token', token);
                localStorage.setItem('userId', userId);
                localStorage.setItem('discountRate', discountRate);

                this.isAuthenticated = true;
                this.userId = userId;
                this.discountRate = discountRate;

                Swal.fire({
                    toast: true,
                    position: 'top-end',
                    icon: 'success',
                    title: 'Giriş Başarılı',
                    showConfirmButton: false,
                    timer: 2000
                });

                this.initializeSignalR();
                router.push('/');
            } catch (error) {
                console.error("Giriş hatası:", error);

                const isWrongCredentials = error.response?.status === 401;
                Swal.fire({
                    icon: 'error',
                    title: 'Hata',
                    text: isWrongCredentials ? 'Geçersiz bayi kodu veya şifre.' : 'Sunucuya ulaşılamadı, lütfen daha sonra tekrar deneyin.',
                    confirmButtonColor: '#dc3545'
                });
            }
        },

        // Formdan gelen bilgilerle backend tarafına kayıt isteği gönderir
        async register(username, password) {
            try {
                await api.post('/api/Auth/register', {
                    username: username,
                    password: password,
                });

                Swal.fire({
                    icon: 'success',
                    title: 'Kayıt başarılı',
                    text: 'Oluşturduğunuz bilgilerle giriş yapabilirsiniz.',
                    confirmButtonColor: '#198754'
                });

                router.push('/login');
            } catch (error) {
                const serverMsg = typeof error.response?.data === 'string' ? error.response.data : null;
                Swal.fire({
                    icon: 'error',
                    title: 'Kayıt başarısız',
                    text: serverMsg ?? 'Bilgilerinizi kontrol edin (şifre en az 8 karakter olmalı).',
                    confirmButtonColor: '#dc3545'
                });
                console.error("Kayıt Hatası:", error);
            }
        },

        //logout metodu
        logout() {
            // Tarayıcı hafızasından bilgileri temizler
            localStorage.removeItem('token');
            localStorage.removeItem('userId');
            localStorage.removeItem('discountRate');

            // State (durum) değişkenlerini sıfırlar
            this.isAuthenticated = false;
            this.userId = null;
            this.discountRate = 0;

            //Canlı bağlantıyı kapat
            this.stopSignalR(); // canlı bağlantıyı kapat

            // Giriş ekranına yönlendirir
            router.push('/login');
        },

        toggleTheme() {
            this.isDarkMode = !this.isDarkMode;
            const theme = this.isDarkMode ? 'dark' : 'light';
            localStorage.setItem('theme', theme);
            document.documentElement.setAttribute('data-bs-theme', theme); // Bootstrap 5 Dark Mode tetikleyicisi
        },
        initTheme() {
            if (this.isDarkMode) {
                document.documentElement.setAttribute('data-bs-theme', 'dark');
            }
        },

        //SignalR ile canlı stok takibi
        async initializeSignalR() {
            if (connection) return; // zaten bağlıysak ikinci bağlantı açma

            connection = new signalR.HubConnectionBuilder()
                .withUrl(`${import.meta.env.VITE_API_URL}/stockHub`, {
                    // Hub kilitlenince token gerekecek, şimdiden gönderiyoruz
                    accessTokenFactory: () => localStorage.getItem('token')
                })
                .withAutomaticReconnect()
                .build();

            connection.on("ReceiveStockUpdate", (productId, newStock) => {
                const product = this.products.find(p => p.id === productId);
                if (product) {
                    product.stockQuantity = newStock;
                }
            });

            try {
                await connection.start();
            } catch (err) {
                console.error("SignalR Bağlantı Hatası: ", err);
                connection = null;
            }
        },
        async stopSignalR() {
            if (connection) {
                await connection.stop();
                connection = null;
            }
        },
        async fetchProducts() {
            this.loading = true;
            try {
                const response = await api.get('/api/Products');
                this.products = response.data;  //OEM kodu ve marka bilgileri veritabanından çekiliyor
            } catch (error) {
                console.error("Ürünler yüklenemedi:", error);
            } finally {
                this.loading = false;
            }
        },
        async fetchOrders() {
            try {
                const response = await api.get('/api/Orders/');
                return response.data;
            } catch (error) {
                console.error("Siparişler çekilemedi", error);
                return [];
            }
        },
        addToCart(product) {
            const existingItem = this.cart.find(item => item.id === product.id);
            if (existingItem) {
                existingItem.quantity++;
            } else {
                this.cart.push({ ...product, quantity: 1 });
            }

            // Sağ alt köşeden çıkan kibar Toast bildirimi
            Swal.fire({
                toast: true,
                position: 'bottom-end',
                icon: 'success',
                title: `${product.name} sepete eklendi!`,
                showConfirmButton: false,
                timer: 2000,

            });
        },
        removeFromCart(productId) {
            this.cart = this.cart.filter(item => item.id !== productId);
        },
        async checkout() {
            if (this.cart.length === 0) return;
            try {
                const payload = {
                    items: this.cart.map(item => ({ productId: item.id, quantity: item.quantity }))
                };
                const { data } = await api.post('/api/Orders', payload);

                // Başarılı sipariş animasyonu
                Swal.fire({
                    icon: 'success',
                    title: 'Siparişiniz Alındı!',
                    text: `Net tutar: ${data.totalAmount.toFixed(2)} ₺`,
                    confirmButtonColor: '#ffc107'
                });

                this.cart = [];
                await this.fetchProducts();
            } catch (error) {
                const data = error.response?.data;
                const serverMsg = typeof data === 'string' ? data : data?.message;
                console.error('Sipariş hatası:', error.response?.status, data);
                
                // Hata veya yetersiz stok animasyonu
                Swal.fire({
                    icon: 'error',
                    title: 'Sipariş Başarısız!',
                    text: serverMsg ?? 'Sipariş oluşturulamadı, lütfen tekrar deneyin.',
                    confirmButtonColor: '#dc3545'
                });
            }
        }
    }
})