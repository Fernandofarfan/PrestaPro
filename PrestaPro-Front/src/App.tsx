import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { lazy, Suspense } from 'react';
import { AuthProvider, useAuth } from './context/AuthContext';
import { Layout } from './components/layout/Layout';
import { Login } from './pages/Login';
import { Register } from './pages/Register';
import { Landing } from './pages/Landing';
import { NotFound } from './pages/NotFound';
import { ToastProvider } from './context/ToastContext';
import { ErrorBoundary } from './components/ui/ErrorBoundary';

const Dashboard = lazy(() => import('./pages/Dashboard').then(m => ({ default: m.Dashboard })));
const CreateLoan = lazy(() => import('./pages/CreateLoan').then(m => ({ default: m.CreateLoan })));
const LoanDetails = lazy(() => import('./pages/LoanDetails').then(m => ({ default: m.LoanDetails })));
const Loans = lazy(() => import('./pages/Loans').then(m => ({ default: m.Loans })));
const Borrowers = lazy(() => import('./pages/Borrowers').then(m => ({ default: m.Borrowers })));
const CreateBorrower = lazy(() => import('./pages/CreateBorrower').then(m => ({ default: m.CreateBorrower })));
const EditBorrower = lazy(() => import('./pages/EditBorrower').then(m => ({ default: m.EditBorrower })));
const BorrowerDetails = lazy(() => import('./pages/BorrowerDetails').then(m => ({ default: m.BorrowerDetails })));
const Payments = lazy(() => import('./pages/Payments').then(m => ({ default: m.Payments })));
const Calculator = lazy(() => import('./pages/Calculator').then(m => ({ default: m.Calculator })));
const CashManagement = lazy(() => import('./pages/CashManagement').then(m => ({ default: m.CashManagement })));
const CollectionRoute = lazy(() => import('./pages/CollectionRoute').then(m => ({ default: m.CollectionRoute })));
const BorrowerPortal = lazy(() => import('./pages/BorrowerPortal').then(m => ({ default: m.BorrowerPortal })));
const ReceiptVerification = lazy(() => import('./pages/ReceiptVerification').then(m => ({ default: m.ReceiptVerification })));
const PublicSimulator = lazy(() => import('./pages/PublicSimulator').then(m => ({ default: m.PublicSimulator })));
const Settings = lazy(() => import('./pages/Settings').then(m => ({ default: m.Settings })));
const AuditLogs = lazy(() => import('./pages/AuditLogs').then(m => ({ default: m.AuditLogs })));
const SuperAdmin = lazy(() => import('./pages/SuperAdmin').then(m => ({ default: m.SuperAdmin })));

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 1000 * 60 * 2, // 2 min
      gcTime: 1000 * 60 * 10,   // 10 min
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

function PageLoader() {
  return (
    <div className="flex flex-col items-center justify-center min-h-[50vh] gap-3 text-muted-foreground">
      <div className="w-8 h-8 border-4 border-emerald-500 border-t-transparent rounded-full animate-spin"></div>
      <p className="text-sm font-medium">Cargando PrestaPro...</p>
    </div>
  );
}

// La raíz es la vidriera del producto: sin sesión muestra la landing pública;
// con sesión entra directo al panel. Las rutas internas (/loans, etc.) quedan
// protegidas porque el layout exige autenticación para renderizar su Outlet.
function HomeGate() {
  const { isAuthenticated } = useAuth();
  if (!isAuthenticated) {
    return <Landing />;
  }
  return <Layout />;
}

function AppRoutes() {
  return (
    <ErrorBoundary>
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route path="/portal" element={<Suspense fallback={<PageLoader />}><BorrowerPortal /></Suspense>} />
        <Route path="/verify/:idPago" element={<Suspense fallback={<PageLoader />}><ReceiptVerification /></Suspense>} />
        <Route path="/simulador" element={<Suspense fallback={<PageLoader />}><PublicSimulator /></Suspense>} />
        
        <Route path="/" element={<HomeGate />}>
          <Route index element={<Suspense fallback={<PageLoader />}><Dashboard /></Suspense>} />
          <Route path="loans" element={<Suspense fallback={<PageLoader />}><Loans /></Suspense>} />
          <Route path="loans/create" element={<Suspense fallback={<PageLoader />}><CreateLoan /></Suspense>} />
          <Route path="loans/:id" element={<Suspense fallback={<PageLoader />}><LoanDetails /></Suspense>} />
          <Route path="borrowers" element={<Suspense fallback={<PageLoader />}><Borrowers /></Suspense>} />
          <Route path="borrowers/create" element={<Suspense fallback={<PageLoader />}><CreateBorrower /></Suspense>} />
          <Route path="borrowers/edit/:dni" element={<Suspense fallback={<PageLoader />}><EditBorrower /></Suspense>} />
          <Route path="borrowers/:dni" element={<Suspense fallback={<PageLoader />}><BorrowerDetails /></Suspense>} />
          <Route path="cobranzas-ruta" element={<Suspense fallback={<PageLoader />}><CollectionRoute /></Suspense>} />
          <Route path="payments" element={<Suspense fallback={<PageLoader />}><Payments /></Suspense>} />
          <Route path="caja" element={<Suspense fallback={<PageLoader />}><CashManagement /></Suspense>} />
          <Route path="calculator" element={<Suspense fallback={<PageLoader />}><Calculator /></Suspense>} />
          <Route path="settings" element={<Suspense fallback={<PageLoader />}><Settings /></Suspense>} />
          <Route path="audit" element={<Suspense fallback={<PageLoader />}><AuditLogs /></Suspense>} />
          <Route path="superadmin" element={<Suspense fallback={<PageLoader />}><SuperAdmin /></Suspense>} />
        </Route>

        <Route path="*" element={<NotFound />} />
      </Routes>
    </ErrorBoundary>
  );
}

function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <ToastProvider>
          <BrowserRouter>
            <AppRoutes />
          </BrowserRouter>
        </ToastProvider>
      </AuthProvider>
    </QueryClientProvider>
  );
}

export default App;
