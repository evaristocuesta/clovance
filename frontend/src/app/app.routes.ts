import { Routes } from '@angular/router';
import { adminGuard, authGuard, publicGuard } from '@core/guards/auth.guard';
import { AuthLayout } from '@layouts/auth-layout/auth-layout';
import { MainLayout } from '@layouts/main-layout/main-layout';

export const routes: Routes = [
    // Public routes with AuthLayout (without navbar, sidebar, etc.)
    {
        path: 'auth', 
        component: AuthLayout, 
        canActivate: [publicGuard],
        children: [
            { path: 'login', loadComponent: () => import('@features/auth/login/login').then(m => m.Login) },
            { path: 'setup', loadComponent: () => import('@features/auth/setup/setup').then(m => m.Setup) },
            { path: 'register', loadComponent: () => import('@features/auth/register-user/register-user').then(m => m.RegisterUser) },
            { path: 'forgot-password', loadComponent: () => import('@features/auth/forgot-password/forgot-password').then(m => m.ForgotPassword) },
            { path: 'reset-password', loadComponent: () => import('@features/auth/reset-password/reset-password').then(m => m.ResetPassword) },
            { path: '', redirectTo: 'login', pathMatch: 'full' }
        ]
    }, 
    // Protected routes (with navigation layout, navbar, sidebar, etc.)
    {
        path: '', 
        component: MainLayout, 
        canActivate: [authGuard],
        children: [
            { path: 'accounts', loadComponent: () => import('@features/accounts/accounts/accounts').then(m => m.Accounts) }, 
            { path: 'transactions', loadComponent: () => import('@features/transactions/transactions/transactions').then(m => m.Transactions) }, 
            { path: 'recurring', loadComponent: () => import('@features/recurring/recurring/recurring').then(m => m.Recurring) }, 
            { path: 'summary', loadComponent: () => import('@features/summary/summary/summary').then(m => m.Summary) }, 
            { path: 'users', canActivate: [adminGuard], loadComponent: () => import('@features/auth/users/users').then(m => m.Users) }, 
            { path: 'categories', canActivate: [adminGuard], loadComponent: () => import('@features/categories/categories/categories').then(m => m.Categories) }, 
            { path: 'account-settings', loadComponent: () => import('@features/auth/account-settings/account-settings').then(m => m.AccountSettings) },
            { path: '', redirectTo: 'transactions', pathMatch: 'full'}
        ]
        
    }, 
    // Redirect not found routes to root (which redirects to login if not authenticated)
    { path: '**', redirectTo: '', pathMatch: 'full' },
];
