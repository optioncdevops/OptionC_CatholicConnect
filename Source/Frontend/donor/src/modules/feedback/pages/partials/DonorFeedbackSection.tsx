import { useState } from 'react'
import { ChevronDown, ChevronUp, Reply } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, IconButton, SecondaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { idToText } from '@app/utilities/valueConvert'
import { FeedbackEntry } from '../../components/FeedbackEntry'
import { useFeedbackList } from '../../hooks/useFeedback'
import type { FeedbackDonorSummary, FeedbackFilter, FeedbackListQuery } from '../../types/Feedback.types'
import { countTitle, organizationFeedbackTitle } from '../../utils/feedbackUtils'
import { FeedbackReplyForm } from './FeedbackReplyForm'

export interface DonorFeedbackSectionProps {
  donor: FeedbackDonorSummary
  /** The applied filters of the page; the card adds its donor. */
  filter: FeedbackFilter
  /** The Admin may reply (Read/Write on the menu); the API checks it again. */
  canWrite: boolean
  pageTitle: string
}

/**
 * One donor card of the Admin Feedback page: a collapsible card "{donor} {replied}/{total}" that, open, pages the donor's feedback in the filter
 * on the server; a feedback without a reply offers Reply, which opens the reply form under it.
 */
export function DonorFeedbackSection({ donor, filter, canWrite, pageTitle }: DonorFeedbackSectionProps) {
  //#region States
  const key = idToText(donor.donorId)
  const [open, setOpen] = useState(false)
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState<number>(appConfig.defaultPageSize)
  const [replyingId, setReplyingId] = useState<number | null>(null)
  const query: FeedbackListQuery = { ...filter, donorId: donor.donorId, pageNumber: pageIndex + 1, pageSize, sortBy: 'posted', sortDescending: true }
  //#endregion

  //#region Hooks
  const { data, isLoading, isFetching, error } = useFeedbackList(query, open)
  //#endregion

  //#region Handlers
  const handlePageSize = (value: number) => {
    setPageSize(value)
    setPageIndex(0)
  }

  const handleCloseReply = () => { setReplyingId(null) }
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id={`sectionDonor${key}`}
      title={countTitle(donor.donorName, donor.respondedCount, donor.totalCount)}
      actions={(
        <IconButton
          id={`ibtnToggleDonor${key}`}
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
            <Text id={`txtNoDonorFeedback${key}`} tone="muted">No Feedback Found.</Text>
          </Show>
          {data?.items.map((row) => (
            <FeedbackEntry
              key={row.feedbackId}
              row={row}
              title={organizationFeedbackTitle(row)}
              actions={canWrite && row.canReply && replyingId !== row.feedbackId
                ? <Button id={`btnOpenReply${idToText(row.feedbackId)}`} size="sm" variant="outline" startIcon={<Icon as={Reply} />} onClick={() => { setReplyingId(row.feedbackId) }}>Reply</Button>
                : undefined}
            >
              <Show when={canWrite && row.canReply && replyingId === row.feedbackId}>
                <FeedbackReplyForm feedbackId={row.feedbackId} pageTitle={pageTitle} onClose={handleCloseReply} />
              </Show>
            </FeedbackEntry>
          ))}
          <Show when={(data?.totalCount ?? 0) > 0}>
            <DataTablePagination id={`tblDonorFeedback${key}`} pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={handlePageSize} />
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
