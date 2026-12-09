## To run
```bash
cd $(git rev-parse --show-toplevel)
JWT_SECRET=$(openssl rand -base64 48) docker compose up --build
```

## Docker operations 
```
docker ps
docker images
docker info --format '{{.DockerRootDir}}'
docker image inspect ghcr.io/lenikota/ruteams/api:latest
```

## To pull build images from ghcr.io
```
docker pull ghcr.io/lenikota/ruteams/api:latest
docker pull ghcr.io/lenikota/ruteams/frontend:latest
```