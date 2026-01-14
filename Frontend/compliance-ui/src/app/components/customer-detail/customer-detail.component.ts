import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService, CustomerProfile, AdverseMediaEvent } from '../../services/api.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-customer-detail',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './customer-detail.component.html',
  styleUrl: './customer-detail.component.css'
})
export class CustomerDetailComponent implements OnInit {
  customerNumber: string = '';
  profile: CustomerProfile | null = null;
  adverseMediaEvents: AdverseMediaEvent[] = [];
  loading: boolean = false;
  error: string | null = null;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private apiService: ApiService
  ) {}

  ngOnInit(): void {
    this.customerNumber = this.route.snapshot.paramMap.get('customerNumber') || '';
    if (this.customerNumber) {
      this.loadProfile();
      this.loadAdverseMediaEvents();
    }
  }

  loadProfile(): void {
    this.loading = true;
    this.error = null;

    this.apiService.getCustomerProfile(this.customerNumber).subscribe({
      next: (data) => {
        this.profile = data;
        this.loading = false;
      },
      error: (err) => {
        this.error = err.error?.error || 'Failed to load customer profile';
        this.loading = false;
      }
    });
  }

  loadAdverseMediaEvents(): void {
    this.apiService.getAdverseMediaEvents(this.customerNumber).subscribe({
      next: (data) => {
        this.adverseMediaEvents = data;
      },
      error: (err) => {
        console.error('Failed to load adverse media events', err);
      }
    });
  }

  goBack(): void {
    this.router.navigate(['/customer-profiles']);
  }

  formatDate(dateString?: string): string {
    if (!dateString) return 'N/A';
    return new Date(dateString).toLocaleString();
  }

  getSeverityClass(severity: string): string {
    const severityLower = severity.toLowerCase();
    if (severityLower === 'high') return 'severity-high';
    if (severityLower === 'medium') return 'severity-medium';
    return 'severity-low';
  }
}

