import { Component, type ErrorInfo, type ReactNode } from 'react'
import { RotateCcw } from 'lucide-react'
import { Alert, Button } from '@app/components/ui'

interface State {
  error: Error | null
}

/** Keeps a render error in one subtree from blanking the whole app. */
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
      <div className="mx-auto max-w-lg space-y-3 p-8">
        <Alert tone="danger" title="Something Went Wrong">{this.state.error.message}</Alert>
        <Button id="btnTryAgain" startIcon={<RotateCcw className="size-4" />} onClick={() => { this.setState({ error: null }) }}>Try Again</Button>
      </div>
    )
  }
}
