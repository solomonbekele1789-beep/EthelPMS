import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { openDB, IDBPDatabase } from 'idb';
import { firstValueFrom } from 'rxjs';

export interface OfflineSyncBatch {
  batchId: string;
  deviceId: string;
  entityType: string;
  payloadJson: string;
  clientCreatedAt: string;
}

@Injectable({ providedIn: 'root' })
export class OfflineQueueService {
  private db?: IDBPDatabase;
  private readonly DB_NAME = 'ethelpms-offline';
  private readonly STORE_NAME = 'queue';
  private deviceId: string;

  constructor(private http: HttpClient) {
    this.deviceId = this.getOrCreateDeviceId();
    this.init();
  }

  private async init(): Promise<void> {
    this.db = await openDB(this.DB_NAME, 1, {
      upgrade(db) {
        if (!db.objectStoreNames.contains('queue')) {
          db.createObjectStore('queue', { keyPath: 'batchId' });
        }
      },
    });
  }

  private getOrCreateDeviceId(): string {
    const key = 'ethelpms-device-id';
    let deviceId = localStorage.getItem(key);
    if (!deviceId) {
      deviceId = crypto.randomUUID();
      localStorage.setItem(key, deviceId);
    }
    return deviceId;
  }

  async enqueue(entityType: string, payload: any): Promise<string> {
    if (!this.db) await this.init();

    const batch: OfflineSyncBatch = {
      batchId: crypto.randomUUID(),
      deviceId: this.deviceId,
      entityType,
      payloadJson: JSON.stringify(payload),
      clientCreatedAt: new Date().toISOString(),
    };

    await this.db!.put(this.STORE_NAME, batch);
    console.log(`[OfflineQueue] Enqueued ${entityType} batch ${batch.batchId}`);
    return batch.batchId;
  }

  async flush(): Promise<{ success: number; failed: number }> {
    if (!this.db) await this.init();

    const batches = await this.db!.getAll(this.STORE_NAME);
    let success = 0;
    let failed = 0;

    for (const batch of batches) {
      try {
        const response = await firstValueFrom(
          this.http.post<{ syncBatchId: string; status: string }>(
            '/api/v1/field-ops/offline-sync/push',
            batch
          )
        );

        if (response.status === 'applied') {
          await this.db!.delete(this.STORE_NAME, batch.batchId);
          success++;
          console.log(`[OfflineQueue] Synced batch ${batch.batchId}`);
        } else {
          failed++;
        }
      } catch (error) {
        console.error(`[OfflineQueue] Failed to sync batch ${batch.batchId}`, error);
        failed++;
      }
    }

    return { success, failed };
  }

  async getQueuedCount(): Promise<number> {
    if (!this.db) await this.init();
    const batches = await this.db!.getAll(this.STORE_NAME);
    return batches.length;
  }

  async clearQueue(): Promise<void> {
    if (!this.db) await this.init();
    await this.db!.clear(this.STORE_NAME);
  }
}
