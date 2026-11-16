import { useEffect } from 'react'
import { appConfig } from '@app/config/app.config'

/** The text of the browser tab for a page: the page title, a bar and the app name (`Diocese Details | Catholic Manager`); the app name alone when there is no title. */
export const pageTitleText = (title: string | undefined, appName: string = appConfig.appName): string => {
  const trimmed = title?.trim() ?? ''
  return trimmed === '' ? appName : `${trimmed} | ${appName}`
}

/** Sets the browser tab title for as long as the page is shown (the page's own title, shown by `PageHeader` or `AuthShell`) and puts the earlier title back when it goes. */
export function usePageTitle(title: string | undefined): void {
  useEffect(() => {
    const previous = document.title
    document.title = pageTitleText(title)
    return () => { document.title = previous }
  }, [title])
}
