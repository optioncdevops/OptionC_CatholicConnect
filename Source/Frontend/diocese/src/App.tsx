import { QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from 'react-router-dom'
import { Toaster } from 'sonner'
import { ErrorBoundary } from '@app/components/layout/ErrorBoundary'
import { queryClient } from '@app/config/queryClient'
import { router } from '@app/routes'
import { useTheme } from '@app/stores/themeStore'

export default function App() {
  const mode = useTheme((s) => s.mode)
  return (
    <ErrorBoundary>
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={router} />
        <Toaster position="top-right" theme={mode} richColors closeButton />
      </QueryClientProvider>
    </ErrorBoundary>
  )
}
