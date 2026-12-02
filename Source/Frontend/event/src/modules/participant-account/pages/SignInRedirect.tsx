import { Navigate, useLocation } from 'react-router-dom'

/** There is one sign-in page for staff and members (`/login`); the old member address `/sign-in` sends a visitor there with the same return state (the checkout order, the page they came from). */
export default function SignInRedirect() {
  const location = useLocation()
  return <Navigate to="/login" replace state={location.state} />
}
