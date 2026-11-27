import { useState } from 'react'
import { ChevronDown, ChevronUp } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Icon, IconButton, SecondaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { idToText } from '@app/utilities/valueConvert'
import { FeedbackEntry } from '../../components/FeedbackEntry'
import { useMyFeedback } from '../../hooks/useFeedback'
import type { FeedbackOrganization, MyFeedbackQuery } from '../../types/Feedback.types'
import { countTitle, myFeedbackTitle } from '../../utils/feedbackUtils'

export interface MyFeedbackSectionProps {
  organization: FeedbackOrganization
  pageTitle: string
}

/** One organisation of the donor's Feedback List: a collapsible card "{name} {replied}/{total}" that, open, pages his feedback there on the server. */
export function MyFeedbackSection({ organization, pageTitle }: MyFeedbackSectionProps) {
  //#region States
  const key = idToText(organization.organizationId)
  const [open, setOpen] = useState(false)
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState<number>(appConfig.defaultPageSize)
  const query: MyFeedbackQuery = { organizationId: organization.organizationId, pageNumber: pageIndex + 1, pageSize, sortBy: 'posted', sortDescending: true }
  //#endregion

  //#region Hooks
  const { data, isLoading, isFetching, error } = useMyFeedback(query, open)
  //#endregion

  //#region Handlers
  const handlePageSize = (value: number) => {
    setPageSize(value)
    setPageIndex(0)
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id={`sectionOrganization${key}`}
      title={countTitle(organization.organizationName, organization.respondedCount, organization.totalCount)}
      actions={(
        <IconButton
          id={`ibtnToggleOrganization${key}`}
          label={open ? 'Hide Feedback' : 'Show Feedback'}
          aria-expanded={open}
          size="sm"
          icon={<Icon as={open ? ChevronUp : ChevronDown} />}
          onClick={() => { setOpen((current) => !current) }}
        />
      )}
    >
      <Show when={open}>
        <Stack gap={3}>
          <Show when={error}>
            <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
          </Show>
          <Show when={isLoading}>
            <Skeleton height="lg" />
          </Show>
          <Show when={!isLoading && !error && (data?.totalCount ?? 0) === 0}>
            <Text id={`txtNoFeedback${key}`} tone="muted">No Feedback Found.</Text>
          </Show>
          {data?.items.map((row) => <FeedbackEntry key={row.feedbackId} row={row} title={myFeedbackTitle(row)} />)}
          <Show when={(data?.totalCount ?? 0) > 0}>
            <DataTablePagination id={`tblOrganizationFeedback${key}`} pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={handlePageSize} />
          </Show>
          <Show when={isFetching && !isLoading}>
            <Skeleton height="sm" />
          </Show>
        </Stack>
      </Show>
    </SecondaryCard>
  )
  //#endregion
}
