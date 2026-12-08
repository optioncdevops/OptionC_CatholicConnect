import { Component, type ErrorInfo, type ReactNode } from 'react'
import { LayoutDashboard, RotateCcw } from '@app/components/icons/fontAwesome'
import { Alert, buttonClass, Button } from '@app/components/ui'

interface State {
  error: Error | null
}

/**
 * Keeps a render error in one subtree from blanking the whole app. The person sees a plain explanation and two ways out; the real error
 * goes to the console only (an error message can carry internal detail, so it is never drawn on the page).
 */
export class ErrorBoundary extends Component<{ children: ReactNode }, State> {
  override state: State = { error: null }

  static getDerivedStateFromError(error: Error): State {
    return { error }
  }

  override componentDidCatch(error: Error, info: ErrorInfo) {
    console.error('Unhandled render error', error, info.componentStack)
  }

  override render() {
    if (!this.state.error) return this.props.children
    return (
      <div className="mx-auto max-w-lg space-y-4 p-8">
        <Alert tone="danger" title="Something Went Wrong">This page could not be shown because of an unexpected problem. Reload the page to try again; if it keeps happening, go back to the dashboard and tell your administrator.</Alert>
        <div className="flex flex-wrap gap-2">
          <Button id="btnReloadPage" startIcon={<RotateCcw className="size-4" aria-hidden />} onClick={() => { window.location.reload() }}>Reload Page</Button>
          <a id="lnkGoToDashboard" href="/" className={buttonClass('outline', 'md')}>
            <LayoutDashboard className="size-4" aria-hidden />
            Go To Dashboard
          </a>
        </div>
      </div>
    )
  }
}
