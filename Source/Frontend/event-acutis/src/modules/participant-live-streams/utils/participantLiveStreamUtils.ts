import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { MyLiveStreamsState } from '../types/ParticipantLiveStream.types'

/** The router state of `/my-live-streams` when it holds a booking, else `undefined`. */
export const toMyLiveStreamsState = (state: unknown): MyLiveStreamsState | undefined => {
  const bookingId = toPositiveInt(idToText((state as Partial<MyLiveStreamsState> | null | undefined)?.bookingId))
  return bookingId === undefined ? undefined : { bookingId }
}
