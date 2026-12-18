import { LayoutDashboard, RotateCcw } from '@app/components/icons/fontAwesome'
import { Alert, buttonClass, Button } from '@app/components/ui'

/** What a person sees when a page cannot be shown: a plain explanation and two ways out. The real error goes to the console only, never on the page. */
export function ErrorNotice() {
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
