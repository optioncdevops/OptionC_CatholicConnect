import { Component, type ErrorInfo, type ReactNode } from 'react'
import { ErrorNotice } from './ErrorNotice'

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
    return <ErrorNotice />
  }
}
