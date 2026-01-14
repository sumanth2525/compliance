import { Component, OnInit } from '@angular/core';
import { ApiService, EtlRunLog } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-datagen',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './datagen.component.html',
  styleUrl: './datagen.component.css'
})
export class DatagenComponent implements OnInit {
  runs: EtlRunLog[] = [];
  loading: boolean = false;
  running: boolean = false;
  error: string | null = null;
  successMessage: string | null = null;

  constructor(private apiService: ApiService) {}

  ngOnInit(): void {
    this.loadRunHistory();
  }

  loadRunHistory(): void {
    this.loading = true;
    this.error = null;

    this.apiService.getEtlRunHistory().subscribe({
      next: (data) => {
        this.runs = data;
        this.loading = false;
      },
      error: (err) => {
        this.error = err.error?.error || 'Failed to load run history';
        this.loading = false;
      }
    });
  }

  runSync(): void {
    this.running = true;
    this.error = null;
    this.successMessage = null;

    this.apiService.runCustomerProfilesSync().subscribe({
      next: (result) => {
        this.running = false;
        this.successMessage = `Sync completed successfully! Rows read: ${result.rowsRead}, Rows merged: ${result.rowsMerged}`;
        this.loadRunHistory();
      },
      error: (err) => {
        this.running = false;
        this.error = err.error?.error || 'Failed to run sync';
      }
    });
  }

  formatDate(dateString?: string): string {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleString();
  }

  getDuration(startedAt: string, endedAt?: string): string {
    if (!endedAt) return 'Running...';
    const start = new Date(startedAt);
    const end = new Date(endedAt);
    const diffMs = end.getTime() - start.getTime();
    const diffSec = Math.floor(diffMs / 1000);
    if (diffSec < 60) return `${diffSec}s`;
    const diffMin = Math.floor(diffSec / 60);
    return `${diffMin}m ${diffSec % 60}s`;
  }

  getStatusClass(status: string): string {
    const statusLower = status.toLowerCase();
    if (statusLower === 'success') return 'status-success';
    if (statusLower === 'failed') return 'status-failed';
    return 'status-running';
  }
}

