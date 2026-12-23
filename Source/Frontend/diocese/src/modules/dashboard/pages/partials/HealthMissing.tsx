import { EmptyState } from '@app/components/ui'

export interface HealthMissingProps {
  /** The text the API gave for the missing data source. */
  source?: string | null
  title?: string
}

/** The quiet empty state for a figure, chart or list that has no data source: it names the source instead of showing an invented number. */
export function HealthMissing({ source, title = 'No Data Source Yet' }: HealthMissingProps) {
  //#region Render
  return <EmptyState compact title={title} description={source ?? 'This information is not recorded in the system yet.'} />
  //#endregion
}
