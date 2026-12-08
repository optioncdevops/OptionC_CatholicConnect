import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { RichTextView, TextLink } from '@app/components/ui'
import type { EmployerProfile } from '../types/JobSearch.types'
import { hiringKindName } from '../utils/jobSearchUtils'
import { EmployerLogo } from './EmployerLogo'

export interface EmployerFactsProps {
  /** The prefix of the ids in PascalCase (`EmployerPage`, `JobEmployer`). */
  idPrefix: string
  employer: EmployerProfile
}

/** An employer read only: the logo, the kind, the website (a link that opens in a new tab) and About. Used by the Employer page and the job page. */
export function EmployerFacts({ idPrefix, employer }: EmployerFactsProps) {
  //#region Render
  return (
    <Stack gap={4}>
      <EmployerLogo idPrefix={idPrefix} employer={employer} />
      <Grid cols={2}>
        <Fact id={`txt${idPrefix}Kind`} label="Kind" value={hiringKindName(employer.unitKind)} />
        <Fact
          id={`txt${idPrefix}Website`}
          label="Website"
          value={employer.website ? <TextLink id={`lnk${idPrefix}Website`} href={employer.website}>{employer.website}</TextLink> : ''}
        />
      </Grid>
      <Show when={employer.about}>
        <RichTextView id={`txt${idPrefix}About`} value={employer.about ?? ''} />
      </Show>
    </Stack>
  )
  //#endregion
}
