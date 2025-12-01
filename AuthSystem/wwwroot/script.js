document.addEventListener('DOMContentLoaded', () => {
    const sections = {
        loading: document.getElementById('loading-section'),
        register: document.getElementById('register-section'),
        login: document.getElementById('login-section'),
        user: document.getElementById('user-section'),
        changePassword: document.getElementById('change-password-section'),
    };

    const showSection = (sectionName) => {
        Object.values(sections).forEach(section => {
            if (section) section.style.display = 'none';
        });
        if (sections[sectionName]) {
            sections[sectionName].style.display = 'flex';
        }
    };

    const showMessage = (elementId, text, isError = false) => {
        const el = document.getElementById(elementId);
        if (!el) return;
        el.textContent = text;
        el.className = 'message'; // Reset classes
        el.classList.add(isError ? 'error' : 'success');
        el.style.display = 'block';
        setTimeout(() => el.style.display = 'none', 5000);
    };

    const api = {
        async fetch(endpoint, options = {}) {
            try {
                const response = await fetch(endpoint, {
                    ...options,
                    headers: { 'Content-Type': 'application/json', ...options.headers },
                });
                // Handle 204 or empty responses first
                if (response.status === 204 || response.headers.get('content-length') === '0') {
                    return { success: response.ok };
                }

                let data = null;
                try {
                    data = await response.json();
                } catch {
                    // Response body is not JSON (e.g., 401 with empty body)
                }

                if (!response.ok) {
                    const message = data?.message || `HTTP ${response.status}`;
                    throw new Error(message);
                }

                return data ?? { success: true };
            } catch (error) {
                console.error(`API Error on ${endpoint}:`, error);
                return { success: false, message: error.message };
            }
        },

        register(data) {
            return this.fetch('/api/auth/register', { method: 'POST', body: JSON.stringify(data) });
        },
        login(data) {
            return this.fetch('/api/auth/login', { method: 'POST', body: JSON.stringify(data) });
        },
        logout() {
            return this.fetch('/api/auth/logout', { method: 'POST' });
        },
        getMe() {
            return this.fetch('/api/auth/me');
        },
        changePassword(data) {
            return this.fetch('/api/auth/change-password', { method: 'POST', body: JSON.stringify(data) });
        }
    };

    const refreshMe = async () => {
        showSection('loading');
        const response = await api.getMe();
        if (response && response.success) {
            const userInfo = document.getElementById('user-info');
            const { username, email, lastLoginAt } = response.data.user;
            userInfo.innerHTML = `
                <div class="user-details">
                    <p><strong>Username:</strong> <span>${username}</span></p>
                    <p><strong>Email:</strong> <span>${email}</span></p>
                    <p><strong>Last Login:</strong> <span>${lastLoginAt ? new Date(lastLoginAt).toLocaleString() : 'N/A'}</span></p>
                </div>
            `;
            showSection('user');
        } else {
            showSection('login');
        }
    };

    // --- Event Listeners ---
    document.getElementById('register-form')?.addEventListener('submit', async (e) => {
        e.preventDefault();
        const formData = new FormData(e.target);
        const data = Object.fromEntries(formData.entries());
        const response = await api.register(data);
        if (response.success) {
            showMessage('register-message', 'Registration successful! Please login.', false);
            setTimeout(() => showSection('login'), 1000);
        } else {
            showMessage('register-message', response.message, true);
        }
    });

    document.getElementById('login-form')?.addEventListener('submit', async (e) => {
        e.preventDefault();
        const formData = new FormData(e.target);
        const data = {
            identifier: formData.get('identifier'),
            password: formData.get('password'),
            rememberMe: formData.get('rememberMe') === 'on'
        };
        const response = await api.login(data);
        if (response.success) {
            await refreshMe();
        } else {
            showMessage('login-message', response.message, true);
        }
    });

    document.getElementById('logout-btn')?.addEventListener('click', async () => {
        const response = await api.logout();
        if (response.success) {
            await refreshMe();
        }
    });
    
    document.getElementById('change-password-btn')?.addEventListener('click', () => showSection('changePassword'));

    document.getElementById('change-password-form')?.addEventListener('submit', async (e) => {
        e.preventDefault();
        const formData = new FormData(e.target);
        const data = Object.fromEntries(formData.entries());
        const response = await api.changePassword(data);
         if (response.success) {
            showMessage('change-password-message', 'Password changed successfully!', false);
            setTimeout(() => showSection('user'), 2000);
            e.target.reset();
        } else {
            showMessage('change-password-message', response.message, true);
        }
    });

    document.querySelectorAll('.link[data-section]').forEach(link => {
        link.addEventListener('click', (e) => {
            const sectionId = e.target.getAttribute('data-section');
            // Map section ID to section key
            const sectionMap = {
                'register-section': 'register',
                'login-section': 'login',
                'user-section': 'user'
            };
            showSection(sectionMap[sectionId] || sectionId);
        });
    });

    // --- Initial Load ---
    refreshMe();
});
